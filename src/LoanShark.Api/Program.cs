using System.Text.Json;
using System.Text.Json.Serialization;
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

var app = builder.Build();

app.MapDefaultEndpoints();
if (entraConfigured)
{
    app.UseAuthentication();
    app.UseAuthorization();
}

app.MapGet("/api/health/live", () => Results.Ok(new { status = "healthy" }));

var api = app.MapGroup("/api");
if (entraConfigured)
{
    api.RequireAuthorization();
}

app.Run();

public partial class Program { }
