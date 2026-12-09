$ErrorActionPreference = 'Stop'

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
$apiAssembly = Join-Path $repositoryRoot 'src\PeerToPeerLending.Api\bin\Release\net10.0\PeerToPeerLending.Api.dll'
if (-not (Test-Path $apiAssembly)) {
    throw "Build the API in Release configuration first: $apiAssembly"
}

$dataDirectory = Join-Path ([System.IO.Path]::GetTempPath()) "ptpl-smoke-$([guid]::NewGuid().ToString('N'))"
$dataFile = Join-Path $dataDirectory 'lending.json'
$baseUrl = 'http://127.0.0.1:5180'
$stdout = Join-Path $dataDirectory 'api.stdout.log'
$stderr = Join-Path $dataDirectory 'api.stderr.log'
$apiProcess = $null
$originalEnvironment = @{
    ASPNETCORE_ENVIRONMENT = $env:ASPNETCORE_ENVIRONMENT
    LENDING_DATA_PATH = $env:LENDING_DATA_PATH
}

function Start-LocalApi {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:LENDING_DATA_PATH = $dataFile
    $script:apiProcess = Start-Process -FilePath 'dotnet' `
        -ArgumentList @("`"$apiAssembly`"", '--urls', $baseUrl) `
        -WorkingDirectory $repositoryRoot `
        -PassThru `
        -RedirectStandardOutput $stdout `
        -RedirectStandardError $stderr
}

function Stop-LocalApi {
    if ($null -ne $script:apiProcess -and -not $script:apiProcess.HasExited) {
        Stop-Process -Id $script:apiProcess.Id -Force
        $script:apiProcess.WaitForExit()
    }
}

function Wait-ForApi {
    $deadline = [DateTime]::UtcNow.AddSeconds(20)
    while ([DateTime]::UtcNow -lt $deadline) {
        if ($script:apiProcess.HasExited) {
            $logs = Get-Content $stderr, $stdout -ErrorAction SilentlyContinue
            throw "API exited before becoming ready.`n$($logs -join [Environment]::NewLine)"
        }

        try {
            $response = Invoke-WebRequest -Uri "$baseUrl/api/health" -TimeoutSec 2 -SkipHttpErrorCheck
            if ($response.StatusCode -eq 200) {
                return
            }
        }
        catch {
            Start-Sleep -Milliseconds 500
            continue
        }

        Start-Sleep -Milliseconds 500
    }

    $logs = Get-Content $stderr, $stdout -ErrorAction SilentlyContinue
    throw "API did not become ready in 20 seconds.`n$($logs -join [Environment]::NewLine)"
}

function Invoke-Api {
    param(
        [Parameter(Mandatory)][string]$Path,
        [ValidateSet('GET', 'POST')][string]$Method = 'GET',
        [object]$Body,
        [int]$ExpectedStatus = 200
    )

    $parameters = @{
        Uri = "$baseUrl$Path"
        Method = $Method
        TimeoutSec = 10
        SkipHttpErrorCheck = $true
    }
    if ($Method -eq 'POST') {
        $parameters.ContentType = 'application/json'
        $parameters.Body = ConvertTo-Json -InputObject $Body -Depth 10 -Compress
    }

    $response = Invoke-WebRequest @parameters
    if ($response.StatusCode -ne $ExpectedStatus) {
        throw "$Method $Path returned $($response.StatusCode), expected $ExpectedStatus`: $($response.Content)"
    }

    if ([string]::IsNullOrWhiteSpace($response.Content)) {
        return $null
    }

    return ConvertFrom-Json -InputObject $response.Content -AsHashtable
}

try {
    New-Item -ItemType Directory -Path $dataDirectory | Out-Null
    Start-LocalApi
    Wait-ForApi

    $health = Invoke-Api -Path '/api/health'
    if ($health.product -ne 'PeerToPeerLending') {
        throw 'Health endpoint returned the wrong product.'
    }

    $profiles = Invoke-Api -Path '/api/profiles'
    if ($profiles.Count -ne 2) {
        throw "Expected two seeded profiles, got $($profiles.Count)."
    }

    $requests = Invoke-Api -Path '/api/requests'
    $sampleRequest = $requests | Where-Object id -eq 'sample-request' | Select-Object -First 1
    if ($null -eq $sampleRequest) {
        throw 'Seeded sample request is missing.'
    }

    $sampleMatches = Invoke-Api -Path "/api/requests/$($sampleRequest.id)/matches"
    $fullMatch = $sampleMatches | Where-Object { $_.offerId -eq 'sample-offer-1' -and $_.matchedAmount -eq 4000 } | Select-Object -First 1
    if ($null -eq $fullMatch) {
        throw 'Seeded match did not return the expected full-amount offer.'
    }

    $profileId = [guid]::NewGuid().ToString('N')
    $profilePayload = @{
        id = $profileId
        fullName = 'Smoke Test Borrower'
        role = 'borrower'
        region = 'Durban'
        language = 'en'
    }
    $borrower = Invoke-Api -Path '/api/profiles' -Method POST -ExpectedStatus 201 -Body $profilePayload
    $retriedBorrower = Invoke-Api -Path '/api/profiles' -Method POST -ExpectedStatus 201 -Body $profilePayload
    if ($retriedBorrower.id -ne $borrower.id) {
        throw 'Retrying the same profile submission created a different record.'
    }
    $request = Invoke-Api -Path '/api/requests' -Method POST -ExpectedStatus 201 -Body @{
        id = [guid]::NewGuid().ToString('N')
        borrowerId = $borrower.id
        amount = 1000
        maximumAnnualRatePercent = 15
        termMonths = 12
        region = 'Durban'
        purpose = 'Home repairs'
    }
    $matches = Invoke-Api -Path "/api/requests/$($request.id)/matches"
    if ($matches.Count -eq 0) {
        throw 'A compatible request returned no matches.'
    }

    $null = Invoke-Api -Path '/api/offers' -Method POST -ExpectedStatus 400 -Body @{
        id = [guid]::NewGuid().ToString('N')
        lenderId = $borrower.id
        amount = 1000
        annualRatePercent = 10
        maximumTermMonths = 12
        region = 'Durban'
        purpose = 'Home repairs'
    }
    $null = Invoke-Api -Path '/api/offers' -Method POST -ExpectedStatus 400 -Body @{
        id = [guid]::NewGuid().ToString('N')
        lenderId = 'sample-lender'
        amount = 1000
        annualRatePercent = 50
        maximumTermMonths = 12
        region = 'Durban'
        purpose = 'Home repairs'
    }
    $null = Invoke-Api -Path '/api/requests' -Method POST -ExpectedStatus 400 -Body @{
        id = [guid]::NewGuid().ToString('N')
        borrowerId = $borrower.id
        amount = 1
        maximumAnnualRatePercent = 15
        termMonths = 12
        region = 'Durban'
        purpose = 'Home repairs'
    }

    Stop-LocalApi
    Start-LocalApi
    Wait-ForApi
    $persistedProfiles = Invoke-Api -Path '/api/profiles'
    if (-not ($persistedProfiles | Where-Object id -eq $borrower.id)) {
        throw 'A saved profile did not survive an API restart.'
    }

    Write-Output 'Smoke test passed: health, seeded data, match, profile/request creation, input rejection, role enforcement, and persistence.'
}
finally {
    Stop-LocalApi
    $env:ASPNETCORE_ENVIRONMENT = $originalEnvironment.ASPNETCORE_ENVIRONMENT
    $env:LENDING_DATA_PATH = $originalEnvironment.LENDING_DATA_PATH
    Remove-Item -LiteralPath $dataDirectory -Recurse -Force -ErrorAction SilentlyContinue
}
