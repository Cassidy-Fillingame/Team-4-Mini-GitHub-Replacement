var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var database = postgres.AddDatabase("minigithub");

var api = builder.AddDotnetProject("api", "../MiniGitHub.Api/MiniGitHub.Api.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.AddExecutable("client", "dotnet", "../MiniGitHub.Client",
        "run", "--project", "MiniGitHub.Client.csproj", "--launch-profile", "http")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
