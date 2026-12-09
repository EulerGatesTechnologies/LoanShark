@description('Globally unique name for the public API app.')
param appName string = 'ptpl-${uniqueString(resourceGroup().id)}'

@description('App Service plan size; S1 and two instances provide the production trial default.')
param skuName string = 'S1'

@description('Standard for the production trial; change to Basic only for a low-cost single-instance demo.')
@allowed([
  'Basic'
  'Standard'
])
param skuTier string = 'Standard'

@description('Use at least two instances for the production trial; one instance is a lower-cost demo only.')
@minValue(1)
@maxValue(10)
param instanceCount int = 2

@description('Microsoft Entra tenant hosting the API and test-user app registrations.')
param entraTenantId string

@description('Application/client ID of the API registration exposing the access_as_user delegated scope.')
param entraApiClientId string

param location string = resourceGroup().location

var appServicePlanName = '${appName}-plan'
var storageAccountName = 'ptpl${uniqueString(resourceGroup().id)}'
var tableDataContributorRoleId = '0a9a7e1f-b9d0-4cc4-a60d-0319b160aaa3'

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: appServicePlanName
  location: location
  kind: 'linux'
  sku: {
    name: skuName
    tier: skuTier
    size: skuName
    capacity: instanceCount
  }
  properties: {
    reserved: true
  }
}

resource lendingStorage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageAccountName
  location: location
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false
    supportsHttpsTrafficOnly: true
    minimumTlsVersion: 'TLS1_2'
  }
}

resource api 'Microsoft.Web/sites@2024-04-01' = {
  name: appName
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      healthCheckPath: '/api/health'
      appSettings: [
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name: 'AZURE_STORAGE_ACCOUNT_NAME'
          value: lendingStorage.name
        }
        {
          name: 'AzureAd__Instance'
          value: 'https://login.microsoftonline.com/'
        }
        {
          name: 'AzureAd__TenantId'
          value: entraTenantId
        }
        {
          name: 'AzureAd__ClientId'
          value: entraApiClientId
        }
        {
          name: 'AzureAd__Audience'
          value: 'api://${entraApiClientId}'
        }
      ]
      alwaysOn: true
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
    }
  }
}

resource appLogs 'Microsoft.Web/sites/config@2024-04-01' = {
  parent: api
  name: 'logs'
  properties: {
    applicationLogs: {
      fileSystem: {
        level: 'Information'
      }
    }
    httpLogs: {
      fileSystem: {
        enabled: true
        retentionInDays: 7
        retentionInMb: 35
      }
    }
  }
}

resource tableDataRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(lendingStorage.id, api.identity.principalId, tableDataContributorRoleId)
  scope: lendingStorage
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', tableDataContributorRoleId)
    principalId: api.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

output AZURE_WEBAPP_NAME string = api.name
output AZURE_WEBAPP_URL string = 'https://${api.properties.defaultHostName}'
output AZURE_STORAGE_ACCOUNT_NAME string = lendingStorage.name
