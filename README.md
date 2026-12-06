# Team-4-Mini-GitHub-Replacement
This is Team 4's .NET 10 Mini GitHub Replacement Project.

## Getting Started

### Prerequisites

- .NET 10 SDK
- PostgreSQL

### Run locally

1. Configure `ConnectionStrings:MiniGitHub` for PostgreSQL.
2. Start the API:
   `dotnet run --project src/MiniGitHub.Api`
3. Start the Blazor WebAssembly client:
   `dotnet run --project src/MiniGitHub.Client`

The API applies migrations at startup and creates the `Student` and `Instructor` Identity roles.

### Run with Aspire

`dotnet run --project src/MiniGitHub.AppHost`

The Aspire host starts PostgreSQL, the API, and the Blazor client.

### Tests

`dotnet test MiniGitHub.slnx`

Coverage report:

`dotnet test MiniGitHub.slnx --collect:"XPlat Code Coverage"`
