# Nullref.Geolocation.LocationService

## What this is
Business logic: `IGeoLocationService` over the data layer, plus the UI models in `Models/`.

## Conventions
Models implement `IModel`, no `DateTime` (NodaTime only; `SourceInfo.LoadedAt` is a `LocalDateTime`, converted from the UTC entity value). Register with `AddGeoLocationServices(connectionString)`.

## Tests
Covered by `Nullref.Geolocation.ApiGateway.Tests` where applicable.

## Known gaps / verification status
See `src/AGENTS.md`.
