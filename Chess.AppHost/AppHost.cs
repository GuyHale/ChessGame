var builder = DistributedApplication.CreateBuilder(args);

// Deployment target. In run mode this does nothing; `aspire publish` turns the resources below
// into a docker-compose.yaml (plus an .env for parameters) and `aspire deploy` runs it.
builder.AddDockerComposeEnvironment("compose");

// The game engine API. Chess.Web finds it through the injected services:gamesapi:* settings.
var gamesApi = builder.AddDotnetProject("gamesapi", "../Chess.GamesApi/Chess.GamesApi.csproj")
    .WithHttpHealthCheck("/health");

// The Blazor UI: the only resource exposed outside the compose network.
builder.AddDotnetProject("web", "../Chess.Web/Chess.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(gamesApi)
    .WaitFor(gamesApi);

// Databases and other dependencies go here too. For example, after adding the
// Aspire.Hosting.PostgreSQL package (aspire add postgres):
//     var db = builder.AddPostgres("postgres").WithDataVolume().AddDatabase("chessdb");
//     gamesApi.WithReference(db).WaitFor(db);
// They run as containers locally and are added to the published compose file.

builder.Build().Run();
