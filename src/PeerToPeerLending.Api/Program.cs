using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using PeerToPeerLending.Api;
using PeerToPeerLending.Api.Dtos;
using PeerToPeerLending.Core;
using PeerToPeerLending.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

var entraTenantId = builder.Configuration["AzureAd:TenantId"];
var entraClientId = builder.Configuration["AzureAd:ClientId"];
var entraConfigured = !string.IsNullOrWhiteSpace(entraTenantId) &&
    !string.IsNullOrWhiteSpace(entraClientId);
if (!entraConfigured && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Configure AzureAd:TenantId and AzureAd:ClientId before running outside Development.");
}

if (entraConfigured)
{
    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));
    builder.Services.AddAuthorization();
}

var storageAccountName = builder.Configuration["AZURE_STORAGE_ACCOUNT_NAME"];
if (!string.IsNullOrWhiteSpace(storageAccountName))
{
    builder.Services.AddSingleton<ILendingStore>(_ => new AzureTableLendingStore(storageAccountName));
}
else
{
    var dataPath = Environment.GetEnvironmentVariable("LENDING_DATA_PATH")
        ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "lending.json");
    builder.Services.AddSingleton<ILendingStore>(_ => new FileLendingStore(dataPath));
}

var app = builder.Build();

app.MapDefaultEndpoints();
if (entraConfigured)
{
    app.UseAuthentication();
    app.UseAuthorization();
}

app.MapGet("/api/health/live", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/api/health", async (ILendingStore store, ILogger<Program> logger) =>
{
    try
    {
        await store.CheckHealthAsync();
        return Results.Ok(new { status = "ready", product = "PeerToPeerLending" });
    }
    catch (Exception exception)
    {
        logger.LogError(exception, "The lending storage readiness check failed.");
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});

var api = app.MapGroup("/api");
if (entraConfigured)
{
    api.RequireAuthorization();
}

api.MapGet("/profiles", async (HttpContext context, ILendingStore store) =>
    Results.Ok(await store.GetProfilesAsync(new GetProfileInput(OwnerId : GetOwnerId(context, app.Environment.IsDevelopment())))));

api.MapPost("/profiles", async (HttpContext context, CreateProfileInput input, ILendingStore store) =>
{
    if (string.IsNullOrWhiteSpace(input.FullName) ||
        !IsValidRecordId(input.Id) ||
        string.IsNullOrWhiteSpace(input.Region) ||
        input.FullName.Length > 100 ||
        input.Region.Length > 100 ||
        !Enum.TryParse<ParticipantRole>(nameof(input.Role),true, out var role) ||
        input.Language is not ("en" or "zu"))
    {
        return Results.BadRequest(new { error = "Provide a name, region, role (lender or borrower), and language (en or zu)." });
    }

    var profile = await store.CreateProfileAsync(new CreateProfileInput ( OwnerId : GetOwnerId(context, app.Environment.IsDevelopment()),
        Id : input.Id,
        FullName : input.FullName.Trim(),
        Role : input.Role,
        Region : input.Region.Trim(),
        Language : input.Language));

    return Results.Created("/api/profiles", profile);
});

api.MapGet("/offers", async (ILendingStore store) => Results.Ok(await store.GetOffersAsync()));

api.MapPost("/offers", async (HttpContext context, CreateOfferInput input, ILendingStore store) =>
{
    if (input.Amount is < 100 or > 100000 ||
        !IsValidRecordId(input.Id) ||
        input.AnnualRatePercent is < 0 or > LendingPolicy.MaximumAnnualRatePercent ||
        input.MaximumTermMonths is < 1 or > 120 ||
        string.IsNullOrWhiteSpace(input.Region) ||
        string.IsNullOrWhiteSpace(input.Purpose) ||
        input.Region.Length > 100 ||
        input.Purpose.Length > 100)
    {
        return Results.BadRequest(new { error = $"Check amount (100–100,000), rate (0–{LendingPolicy.MaximumAnnualRatePercent}% per year), term (1–120 months), region, and purpose." });
    }

    var offer = await store.CreateOfferAsync(input with { OwnerId = GetOwnerId(context, app.Environment.IsDevelopment()), Region = input.Region.Trim(), Purpose = input.Purpose.Trim() }); 

    return offer is null
        ? Results.BadRequest(new { error = "A registered lender profile that you own is required before publishing an offer." })
        : Results.Created($"/api/offers/{offer.Id}", offer);
});

api.MapGet("/requests", async (HttpContext context, ILendingStore lendingStore) =>
    Results.Ok(await lendingStore.GetRequestsAsync(new GetRequestsInput(OwnerId : GetOwnerId(context, app.Environment.IsDevelopment())))));

api.MapPost("/requests", async (HttpContext httpContext, CreateRequestInput createRequestInput, ILendingStore lendingStore) =>
{
    if (createRequestInput.Amount is < 100 or > 100000 ||
        !IsValidRecordId(createRequestInput.Id) ||
        createRequestInput.MaximumAnnualRatePercent is < 0 or > LendingPolicy.MaximumAnnualRatePercent ||
        createRequestInput.TermMonths is < 1 or > 120 ||
        string.IsNullOrWhiteSpace(createRequestInput.Region) ||
        string.IsNullOrWhiteSpace(createRequestInput.Purpose) ||
        createRequestInput.Region.Length > 100 ||
        createRequestInput.Purpose.Length > 100)
    {
        return Results.BadRequest(new { error = $"Check amount (100–100,000), maximum rate (0–{LendingPolicy.MaximumAnnualRatePercent}% per year), term (1–120 months), region, and purpose." });
    }

    var request = await lendingStore.CreateRequestAsync(createRequestInput with { Region = createRequestInput.Region.Trim(), Purpose = createRequestInput.Purpose.Trim(), OwnerId = GetOwnerId(httpContext, app.Environment.IsDevelopment()) });
    return request is null
        ? Results.BadRequest(new { error = "A registered borrower profile that you own is required before publishing a request." })
        : Results.Created($"/api/requests/{request.Id}", request);
});

api.MapGet("/requests/{id}/matches", async (string id, HttpContext context, ILendingStore store) =>
{
    var matches = await store.FindMatchesAsync(new FindMatchesInput ( OwnerId : GetOwnerId(context, app.Environment.IsDevelopment())));

    return matches is null ? Results.NotFound(new { error = "No request exists with that ID." }) : Results.Ok(matches);
});

app.Run();

static string GetOwnerId(HttpContext context, bool development)
{
    var ownerId = context.User.FindFirstValue("oid") ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!string.IsNullOrWhiteSpace(ownerId))
    {
        return ownerId;
    }

    if (development)
    {
        return "local";
    }

    throw new UnauthorizedAccessException("The authenticated Entra identity did not include a user identifier.");
}

static bool IsValidRecordId(string? id) => !string.IsNullOrWhiteSpace(id) && Guid.TryParseExact(id, "N", out _);

public partial class Program { }
