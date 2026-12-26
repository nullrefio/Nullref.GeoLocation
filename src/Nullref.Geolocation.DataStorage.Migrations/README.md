# Nullref.Geolocation.DataStorage.Migrations

Console app that applies EF Core migrations to the GeoLocation PostgreSQL
database, then seeds it with City/State/Zip reference data (see
`SeedData/NOTICE.md` for where that data comes from).

The `Migrations/` folder already contains a real, `dotnet ef`-scaffolded
`InitialCreate` migration - this whole pipeline (restore, build, `dotnet ef
migrations add`, and a full `dotnet run` against a real PostgreSQL 16
instance) has been run and verified: it creates `state`/`city`/`zip`,
creates `public.calc_distance`, and loads all 52 states/territories, 29,542
cities (27,516 with a known population) and 40,979 ZIP codes (100% with
lat/long, ~80% with real Census per-ZIP population) in a few seconds. See
`SeedData/NOTICE.md` for exactly where the numbers come from.

> **Update (data augmentation):** the seed data is now produced by
> `Nullref.Geolocation.DataBuilder` into `D:\geo\seed` (or `GEO_SEED_DIR` / `GEO_DATA_DIR`), with a
> `manifest.json`. `dotnet run` loads every dataset whose hash differs from `dataset_version` (upsert by natural
> key, rows missing from the new build are deleted), then fills `zip.geom` and downloads the ZCTA boundary
> shapefile to `GEO_BOUNDARY_DIR` (default `D:\geo\boundaries`) into `zcta_boundary`. The database needs PostGIS
> (`postgis/postgis` image). The bundled `SeedData/*.csv` are only the fallback when no manifest is found.

## One-time setup

You need a PostgreSQL server reachable at the connection string in
`appsettings.development.json` (defaults to
`Host=localhost;Database=geolocation;Username=postgres;Password=postgres`,
matching the other Nullref Postgres projects' local dev convention).
Create the (empty) `geolocation` database first - `dotnet ef database
update` / `context.Database.Migrate()` create tables inside it but not the
database itself:

```
createdb -U postgres geolocation
```

## Apply migrations + seed data

```
dotnet run
```

This:

1. Runs `context.Database.Migrate()` - creates the `state`, `city`, `zip`
   tables from `Migrations/20260914115014_InitialCreate.cs` (idempotent;
   safe to re-run).
2. Creates/replaces the `public.calc_distance` SQL function (the Postgres
   equivalent of the old `dbo.CalcDistance` SQL Server scalar function used
   for nearest-ZIP ordering).
3. Bulk-loads `SeedData/states.csv`, `cities.csv`, `zips.csv` via Postgres'
   binary `COPY` protocol - only if the `state` table is currently empty, so
   it's safe to run repeatedly (e.g. on every deploy) without duplicating
   rows.

Point `ConnectionStrings:GeoLocation` (via `appsettings.development.json`,
or the `ConnectionStrings__GeoLocation` environment variable for a
container/CI deploy) at whichever database you want to migrate + seed.

## If you change the entity model later

If you add/change a column on `City`/`State`/`Zip` (or `AuditableEntityBase`)
after this, scaffold a follow-up migration the normal way from this
project's folder:

```
dotnet tool install --global dotnet-ef   # once, if you don't have it
dotnet ef migrations add <SomeChangeName>
```

`DesignTimeDbContextFactory` only needs a connection string to *look* valid
to build `DbContextOptions` - `migrations add` does not open a connection.
`POSTGRES_CONNECTION_STRING` env var overrides the default if you want to
point it elsewhere.
