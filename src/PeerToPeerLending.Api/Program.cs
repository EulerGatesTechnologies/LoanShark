using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using PeerToPeerLending.Api;
using PeerToPeerLending.Core;

var builder = WebApplication.CreateBuilder(args);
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
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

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
    Results.Ok(await store.GetProfilesAsync(GetOwnerId(context, app.Environment.IsDevelopment()))));
api.MapPost("/profiles", async (HttpContext context, CreateProfileInput input, ILendingStore store) =>
{
    if (string.IsNullOrWhiteSpace(input.FullName) ||
        !IsValidRecordId(input.Id) ||
        string.IsNullOrWhiteSpace(input.Region) ||
        input.FullName.Length > 100 ||
        input.Region.Length > 100 ||
        !Enum.TryParse<ParticipantRole>(input.Role, true, out var role) ||
        input.Language is not ("en" or "zu"))
    {
        return Results.BadRequest(new { error = "Provide a name, region, role (lender or borrower), and language (en or zu)." });
    }

    var result = await store.CreateProfileAsync(
        GetOwnerId(context, app.Environment.IsDevelopment()),
        input.Id,
        input.FullName.Trim(),
        role,
        input.Region.Trim(),
        input.Language);
    return result.IsSuccess
        ? Results.Created("/api/profiles", result.Value)
        : Results.Conflict(new { error = result.Error!.Message });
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
        input.Purpose.Length > 100 ||
        input.PublicLenderName?.Length > 100)
    {
        return Results.BadRequest(new { error = $"Check amount (100–100,000), rate (0–{LendingPolicy.MaximumAnnualRatePercent}% per year), term (1–120 months), region, and purpose." });
    }

    var result = await store.CreateOfferAsync(
        GetOwnerId(context, app.Environment.IsDevelopment()),
        input.Id,
        input.LenderId,
        input.Amount,
        input.AnnualRatePercent,
        input.MaximumTermMonths,
        input.Region.Trim(),
        input.Purpose.Trim(),
        string.IsNullOrWhiteSpace(input.PublicLenderName) ? null : input.PublicLenderName.Trim());
    return result.IsSuccess
        ? Results.Created($"/api/offers/{result.Value!.Id}", result.Value)
        : MapFailure(result.Error!);
});

api.MapGet("/requests", async (HttpContext context, ILendingStore store) =>
    Results.Ok(await store.GetRequestsAsync(GetOwnerId(context, app.Environment.IsDevelopment()))));
api.MapPost("/requests", async (HttpContext context, CreateRequestInput input, ILendingStore store) =>
{
    if (input.Amount is < 100 or > 100000 ||
        !IsValidRecordId(input.Id) ||
        input.MaximumAnnualRatePercent is < 0 or > LendingPolicy.MaximumAnnualRatePercent ||
        input.TermMonths is < 1 or > 120 ||
        string.IsNullOrWhiteSpace(input.Region) ||
        string.IsNullOrWhiteSpace(input.Purpose) ||
        input.Region.Length > 100 ||
        input.Purpose.Length > 100)
    {
        return Results.BadRequest(new { error = $"Check amount (100–100,000), maximum rate (0–{LendingPolicy.MaximumAnnualRatePercent}% per year), term (1–120 months), region, and purpose." });
    }

    var result = await store.CreateRequestAsync(
        GetOwnerId(context, app.Environment.IsDevelopment()),
        input.Id,
        input.BorrowerId,
        input.Amount,
        input.MaximumAnnualRatePercent,
        input.TermMonths,
        input.Region.Trim(),
        input.Purpose.Trim());
    return result.IsSuccess
        ? Results.Created($"/api/requests/{result.Value!.Id}", result.Value)
        : MapFailure(result.Error!);
});

api.MapGet("/requests/{id}/matches", async (string id, HttpContext context, ILendingStore store) =>
{
    var result = await store.FindMatchesAsync(GetOwnerId(context, app.Environment.IsDevelopment()), id);
    return result.IsSuccess
        ? Results.Ok(result.Value)
        : Results.NotFound(new { error = result.Error!.Message });
});

app.MapFallbackToFile("index.html");

app.Run();

static string GetOwnerId(HttpContext context, bool development)
{
    var ownerId = context.User.FindFirstValue("oid")
        ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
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

static bool IsValidRecordId(string? id) =>
    !string.IsNullOrWhiteSpace(id) &&
    Guid.TryParseExact(id, "N", out _);

static IResult MapFailure(ResultError error) =>
    error.Kind == ResultErrorKind.Conflict
        ? Results.Conflict(new { error = error.Message })
        : Results.BadRequest(new { error = error.Message });

public sealed record CreateProfileInput(string Id, string FullName, string Role, string Region, string Language);
public sealed record CreateOfferInput(string Id, string LenderId, decimal Amount, decimal AnnualRatePercent, int MaximumTermMonths, string Region, string Purpose, string? PublicLenderName = null);
public sealed record CreateRequestInput(string Id, string BorrowerId, decimal Amount, decimal MaximumAnnualRatePercent, int TermMonths, string Region, string Purpose);

public partial class Program { }
