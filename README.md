# Nullref GeoLocation

A REST API for US ZIP codes, cities, counties, states and metro areas: lookup by name or coordinates, radius search,
ZIP boundaries and demographic profiles, built entirely from free public data.

**.NET 10 · ASP.NET Core · EF Core · PostgreSQL + PostGIS** · Live: [geolookup.cc](https://geolookup.cc/)

## What it does

- Resolve a ZIP from free text, a city and state, or a latitude and longitude
- Find every ZIP within a radius, ordered by distance
- Type-ahead "City, State Zip" suggestions, ordered by population
- Look up states, counties (FIPS) and metro areas (CBSA), and see how a ZIP splits across counties
- Census ACS demographic profiles for ZIPs, cities and counties, with state and national comparisons
- ZIP outlines as GeoJSON

## Coverage

Nationwide US reference data, joined from authoritative public sources and validated at build time.

| Data | Approximate count |
| --- | --- |
| ZIP codes, including PO box and unique ZIPs | 41,000 |
| Cities and places | 29,500 |
| Counties and county equivalents | 3,200 |
| Metro and micropolitan areas | 935 |
| States, plus DC and the Marshall Islands | 52 |
| ZIP-to-county links | 54,000 |
| ZIP-to-congressional-district links | 45,800 |
| Demographic profiles: ZIP areas (ZCTAs) | 33,600 |
| Demographic profiles: Census places | 20,300 |
| Demographic profiles: counties and states | every one listed above |

Each ZIP and city can carry population, location and more, with demographic figures from the Census ACS 5-year
estimates (2020-2024). `GET /api/v1/location/sources` reports the vintage of every source loaded.

Counts are for a full `DataBuilder` build (October 2026); the seed files in this repository hold only the basic
states, cities and ZIPs.

## Using the API

Base path: `/api/v1/location`. Interactive docs (Swagger UI) are at `/api/swagger`.

```sh
curl "http://localhost:5200/api/v1/location/zip?term=30301"
curl "http://localhost:5200/api/v1/location/zip/radius?latitude=33.749&longitude=-84.388&radiusMiles=10"
curl "http://localhost:5200/api/v1/location/county/13121"
```

| Endpoint (GET) | Returns |
| --- | --- |
| `zip?term=` | ZIP from a ZIP, "city, state" or partial text |
| `zip/coordinates?latitude=&longitude=` | Nearest ZIP (optional `isExact`, default `true`) |
| `zip/city-state?city=&state=` | ZIP for a city and state |
| `zip/validate?zipCode=` | `true` if the ZIP is known |
| `zip/radius?latitude=&longitude=&radiusMiles=` | ZIPs within the radius, nearest first |
| `zip/{zip}/county-split` | Counties the ZIP touches, with the share of addresses in each |
| `zip/{zip}/profile` | Demographic profile |
| `zip/{zip}/boundary` | Simplified outline (GeoJSON) |
| `lookup?term=` | Matching "City, State Zip" strings |
| `state?name=` / `states` | One state / all states |
| `counties?state=` / `county/{fips}` | Counties of a state / one county |
| `county/{fips}/demographic-profile` | Demographic profile |
| `city/details?city=&state=` | Population, county, metro and Wikidata links |
| `city/profile?city=&state=` | Demographic profile |
| `metro/{cbsa}` | Metro or micropolitan area with its counties |
| `sources` | Data sources, licences, vintages and load dates |

### From .NET, over HTTP

`Nullref.Geolocation.ApiGateway.ApiClient` is a typed client (MIT) generated from the API's OpenAPI document.

```sh
dotnet nuget add source https://nuget.nullref.io/index.json --name nullref
dotnet add package Nullref.Geolocation.ApiGateway.ApiClient
```

```csharp
var client = new LocationClient("http://localhost:5200", new HttpClient());

var zip = await client.ZipAsync("30301");
var states = await client.StatesAsync();
var matches = await client.LookupAsync("Atlanta");
```

### From .NET, in process

Skip HTTP and call the service library directly against the database:

```csharp
services.AddGeoLocationServices(connectionString); // then inject IGeoLocationService
```

## Running it

> **Build note:** the data tools (`DataBuilder`, `DataStorage.Migrations`) and the API client build from public packages.
> `LocationService`, `ApiGateway` and their tests also need `Nullref.Common.*` packages that are not published on
> nuget.org, so the API itself, including its Docker image, does not build without access to them.

You need the .NET 10 SDK and PostgreSQL with PostGIS.

```sh
createdb -U postgres geolocation

# Set the connection string (or use an appsettings.development.json file)
export ConnectionStrings__GeoLocation="Host=localhost;Database=geolocation;Username=postgres;Password=postgres"

dotnet run --project src/Nullref.Geolocation.DataStorage.Migrations   # schema and seed data
dotnet run --project src/Nullref.Geolocation.ApiGateway               # http://localhost:5200/api/swagger
```

In PowerShell, set the variable with `$env:ConnectionStrings__GeoLocation = "..."`.

- Docker Desktop: see [docker/README.md](docker/README.md)
- Deploying to a server: see [deploy/README.md](deploy/README.md)

## Data

Two console apps in this repository load the database:

1. `Nullref.Geolocation.DataBuilder` downloads the public sources and writes the data files.
2. `Nullref.Geolocation.DataStorage.Migrations` creates the schema and loads those files into PostgreSQL. It uses the
   `DataBuilder` output when there is one, and otherwise the seed files in the repository. It also downloads the ZIP
   boundaries, and is safe to run again.

The seed CSVs in the repository are a basic fallback (states, cities, ZIPs). The full dataset (counties, metros,
profiles, boundaries) is built by `Nullref.Geolocation.DataBuilder`, which needs free Census and HUD API keys:

```sh
export CENSUS_API_KEY=...   # api.census.gov/data/key_signup.html
export HUD_API_TOKEN=...    # huduser.gov
dotnet run --project src/Nullref.Geolocation.DataBuilder -- build
```

The output goes to `GEO_DATA_DIR` (default `D:\geo`); set it on macOS or Linux. Then run the migrations app to load it.

## Project layout

| Project | Role |
| --- | --- |
| `DataStorage` | EF Core entities and database context |
| `DataStorage.Migrations` | Creates the schema and loads data |
| `DataBuilder` | Downloads, joins and validates the public sources |
| `LocationService` | Lookup logic, usable as a library |
| `ApiGateway` | The REST API |
| `ApiGateway.ApiClient` | Generated .NET client |
| `Website` | React front end for the API |

More detail is in [AGENTS.md](AGENTS.md).

## Data attribution

- ZIP and city data from [GeoNames](https://www.geonames.org/), licensed
  [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
- This product uses the Census Bureau Data API but is not endorsed or certified by the Census Bureau.
- Other sources include HUD-USPS, OMB, BTS, USGS, FEMA and Wikidata. `GET /api/v1/location/sources` lists each with
  its licence.

## License

The code is released under the [MIT License](LICENSE). The data keeps the terms of its sources, listed above.
