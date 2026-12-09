
var builder = DistributedApplication.CreateBuilder(args);

var azureSqlDatabase = builder
    .AddAzureSqlServer("LoanShark-sql")
                     .RunAsContainer()
                     .AddDatabase("LoanSharkDbContext");

var api = builder
    .AddProject<Projects.LoanShark_Api>("LoanShark-api")
                 .WithReference(azureSqlDatabase)
                 .WaitFor(azureSqlDatabase);

builder.AddProject<Projects.LoanShark_Web>("LoanShark-web")
       .WithExternalHttpEndpoints()
       .WithReference(api)
       .WaitFor(api);


if (builder.ExecutionContext.IsRunMode)
{
    builder.AddExecutable("maui-windows", "dotnet", "../LoanShark.Maui", "run", "-f", "net10.0-windows10.0.19041.0")
           .WithReference(api)
           .WaitFor(api);
}

builder.Build().Run();
