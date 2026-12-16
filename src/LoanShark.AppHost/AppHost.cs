var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddAzureSqlServer("sql")
    .RunAsContainer()
    .AddDatabase("sqldata");

var api = builder.AddProject<Projects.LoanShark_Api>("api")
    .WithReference(sql)
    .WithEnvironment("ApplyMigrationsOnStartup", "true")
    .WaitFor(sql);

builder.AddProject<Projects.LoanShark_Web>("web")
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
