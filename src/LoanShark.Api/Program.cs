using System.Text.Json;
using System.Text.Json.Serialization;
using LoanShark.Api;
using LoanShark.Interfaces;
using LoanShark.ServiceDefaults;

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

app.Run();

public partial class Program { }
