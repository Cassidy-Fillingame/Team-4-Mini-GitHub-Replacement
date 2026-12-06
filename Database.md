# Database

PostgreSQL is the configured database provider. Configure `ConnectionStrings:MiniGitHub` or use the development default.

EF Core entity configurations are used for every domain entity. The initial migration is in `src/MiniGitHub.Data/Migrations`.

Apply migrations automatically by starting the API, or manually with:

`dotnet ef database update --project src/MiniGitHub.Data --startup-project src/MiniGitHub.Api`
