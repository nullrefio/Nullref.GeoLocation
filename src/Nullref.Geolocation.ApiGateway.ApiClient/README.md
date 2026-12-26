# Nullref.Geolocation.ApiGateway.ApiClient

Generated C# client for the Nullref GeoLocation REST API.

## Regenerating the client

1. Start the `Nullref.Geolocation.ApiGateway` project locally.
2. From this project directory, run:

```
nswag run nswag.json
```

Or simply build in Debug configuration — the `NSwag` MSBuild target will regenerate `model.g.cs` automatically.

## Install

```sh
dotnet nuget add source https://nuget.nullref.io/index.json --name nullref
dotnet add package Nullref.Geolocation.ApiGateway.ApiClient
```

## Usage

```csharp
var httpClient = new HttpClient();
var client = new LocationClient("https://your-api-host", httpClient);

var zipInfo = await client.ZipAsync("30301");
var states  = await client.StatesAsync();
var lookup  = await client.LookupAsync("Atlanta");
```

## Release notes

### Data augmentation, phase 1 (population fix)

All changes are additive (new nullable properties); nothing was renamed or removed.

- `ZipInfo` gains `Population`, `PopulationYear`, `IsResidential`, `ParentZcta`.
- `StateInfo` gains `Population`, `PopulationYear`.
- **Behaviour change:** `ZipInfo.Population` is now the Census ACS 5-year (2020-2024) estimate for the ZIP's ZCTA.
  ZIPs that are not a ZCTA (PO box, unique, military) now return `null` instead of a city/metro figure; use
  `IsResidential` and `ParentZcta` to tell them apart. ZIP population totals previously summed to about 7x the US
  population because of that fallback.
