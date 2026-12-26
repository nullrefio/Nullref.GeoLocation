# Nullref.Geolocation.DataStorage

## What this is
EF Core data layer: entities (`Entity/`), configurations (`Configuration/`) and `GeoLocationDataContext` (snake_case naming).

## Conventions
Integer identity keys; indexes declared with `HasIndex` in configurations (deliberately unchanged, see `src/AGENTS.md`). No `HasData` (convention test). Entities store UTC `DateTime`.

## Tests
Covered by `Nullref.Geolocation.ApiGateway.Tests` where applicable.

## Known gaps / verification status
See `src/AGENTS.md`.
