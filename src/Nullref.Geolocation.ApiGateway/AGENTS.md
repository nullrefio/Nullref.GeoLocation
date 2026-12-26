# Nullref.Geolocation.ApiGateway

## What this is
ASP.NET Core Web API exposing `LocationController` under `/api/v1/location`; Swagger at `/api/swagger`.

## Conventions
`Installers/` (controllers + NodaTime JSON, Swagger), `Infrastructure/` (`DefaultApiResponses`, `ExceptionHandlerMiddleware`). `Program.cs` sets culture en-US and registers the exception handler after the developer exception page. Add `[SwaggerOperation]` and `[FromX, Required]` to every new action.

## Tests
Covered by `Nullref.Geolocation.ApiGateway.Tests` where applicable.

## Known gaps / verification status
See `src/AGENTS.md`.
