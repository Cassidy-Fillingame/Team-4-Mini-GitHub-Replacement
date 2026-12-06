# Architecture

The solution follows Clean Architecture:

- `MiniGitHub.Domain`: entities, enums, and domain behavior.
- `MiniGitHub.Contracts`: API request and response records.
- `MiniGitHub.Application`: repository contracts and application services.
- `MiniGitHub.Data`: EF Core context, entity configurations, repositories, and migrations.
- `MiniGitHub.Api`: JWT/Identity authentication and Minimal API endpoints.
- `MiniGitHub.Client`: Fluent UI Blazor WebAssembly interface.
- `MiniGitHub.AppHost`: Aspire orchestration for PostgreSQL, API, and client.
- `MiniGitHub.ServiceDefaults`: Shared health checks, telemetry, and resilience.

The Domain layer does not reference ASP.NET Core, EF Core, or Blazor. The API composes application and data dependencies with constructor injection.
