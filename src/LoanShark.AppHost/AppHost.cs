using Projects;

var builder = DistributedApplication.CreateBuilder(args);

var sqlServer = builder
    .AddAzureSqlServer("sql")
    .RunAsContainer();

var database = sqlServer
    .AddDatabase("sqldata");

var loanSharkApi = builder
    .AddProject<LoanShark_Api>("loan-shark-api")
    .WithReference(database);

builder.AddProject<LoanShark_Web>("loan-shark-web")
    .WithExternalHttpEndpoints()
    .WithReference(loanSharkApi);

var peerToPeerApi = builder
    .AddProject<PeerToPeerLending_Api>("marketplace-api")
    .WithExternalHttpEndpoints();

builder.AddProject<PeerToPeerLending_Web>("PeerToPeerLending-Web")
    .WithReference(peerToPeerApi);

builder.Build().Run();