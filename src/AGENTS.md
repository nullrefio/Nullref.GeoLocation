# src: Nullref.GeoLocation .NET solution

## What this is
`Nullref.GeoLocation.slnx` (.NET 10): the ZIP/city/state lookup platform. The repo-root `AGENTS.md` has the platform overview, data build and deploy notes; this file is the .NET-side index and the record of how the code follows `C:\code\standards\standards.md`.

## Layout (dependency order, bottom to top)
`DataStorage` -> `LocationService` -> `ApiGateway` -> `ApiGateway.ApiClient` (generated) / `ApiGateway.Tests`; `DataStorage.Migrations`, `DataBuilder` and `ApiGateway.TestHarness` are separate executables; `Website` is the React app (own `AGENTS.md`). Each project has its own `AGENTS.md`.

## Conventions
- Build: central package management, internal packages pinned to an exact version, `.editorconfig`, `.gitattributes` (CRLF; LF for sh/yml/tf), `global.json`, `NU1902;NU1903` suppressed in `Directory.Build.props`, `InternalsVisibleTo $(AssemblyName).Tests` in every library.
- UI models (`LocationService/Models`) implement `IModel` and never carry `DateTime`; dates are NodaTime `LocalDate` / `LocalDateTime`. Entities keep UTC `DateTime`; the service converts.
- Every controller action has `[SwaggerOperation(Summary)]`, `[FromX, Required]` parameters, and responses documented by `DefaultApiResponses` (or an explicit `[ProducesResponseType]`, which replaces it).
- The committed `ApiGateway/generated/swagger.json` is the contract. `ApiSpecTest` regenerates it and the client in Debug and fails in Release when it is stale; change endpoints, swagger, `model.g.cs` and the website's `api-schema.d.ts` in the same commit.
- Convention tests live in `ApiGateway.Tests/ConventionTests.cs` (plain reflection).

## Deliberate deviations (do not "fix" these back)
- No permissions or `[HasPermission]`: the API is public and read-only, with no users. Hence no 401/403/429 in `DefaultApiResponses`.
- Swagger UI stays public in every environment (the website links to it), where the standard says Development only.
- Integer identity primary keys and `HasIndex` in configurations stay as they are; the schema is live and was explicitly left unchanged (no Guid keys, no `[Indexed]`/`MaxLengthValues`/`ContextBase` conversion yet).
- No MediatR, `ServiceBase`, `Domain.Types` or `Infrastructure` projects: `IGeoLocationService` is a plain in-process library.
- No `Nullref.Common.FluentReflection` in the local feed, so convention tests use plain reflection.

## Known gaps / verification status
- Built and tested in a Linux workspace (`dotnet test` on `ApiGateway.Tests`, all passing, mocked service, no Postgres). Not run against a real database. `DataBuilder`, `Migrations` and `TestHarness` were not rebuilt in that workspace.
- `ExceptionHandlerMiddleware` is covered only by compilation and the endpoint tests; there is no test that forces a 500.
- `ApiGateway` and `LocationService` now reference `Nullref.Common.*` packages from the private feed (`C:\code\nullref-nuget`). `deploy.bat` publishes on a machine that has the feed, so it is unaffected, but `docker/Dockerfile` restores from nuget.org only (`docker/nuget.docker.config`) and will fail to restore until the feed is made available to that build.
- The ApiClient package needs a new version before outside consumers pick up the contract change (`SourceInfo.LoadedAt`, documented 400 responses).
