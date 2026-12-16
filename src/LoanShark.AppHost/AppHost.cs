var builder = DistributedApplication.CreateBuilder(args);

var sqlServer = builder.AddAzureSqlServer("sql")
    .RunAsContainer();
var database = sqlServer.AddDatabase("sqldata");

var api = builder.AddProject<Projects.LoanShark_Api>("api")
    .WithReference(database)
    .WithEnvironment("ApplyMigrationsOnStartup", "true")
    .WaitFor(database);

builder.AddProject<Projects.LoanShark_Web>("web")
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
