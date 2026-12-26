# Nullref.Geolocation.DataBuilder

Builds the GeoLocation reference data from public sources (see `docs/data-augmentation-plan.md`). Output is a set of
CSVs and a `manifest.json` consumed by `Nullref.Geolocation.DataStorage.Migrations`.

```
set CENSUS_API_KEY=...
set HUD_API_TOKEN=...
dotnet run -- build [--phase N] [--offline] [--no-gates] [--elevation] [--legacy]
dotnet run -- verify-legacy      # compare a --legacy build with the old CSVs (phase 0 check)
dotnet run -- notice             # write NOTICE.md (attributions) from sources.json
```

All files live outside git, under `GEO_DATA_DIR` (default `D:\geo`): `cache\` (downloads, resumable), `seed\`
(output), `boundaries\` (ZCTA shapefile, fetched by the migrations job). Downloads are cached; delete a file in
`cache\` to refetch it. API keys are never written to logs or cache names.

Stages (`Stages/StageList.cs`) run in order and each is tagged with a phase; `--phase N` stops at phase N.
Columns carry a phase too (`Schema.cs`), so an earlier-phase build never writes later-phase columns. Validation gates
(`ctx.Gate`) fail the build; `--no-gates` still writes the files and reports every failure.

| Phase | Adds |
| --- | --- |
| 0-1 | base tables, ZCTA/place/state population, parent ZCTA |
| 2 | HUD crosswalk, counties, CBSA, area and density |
| 3 | time zone, congressional district, elevation (`--elevation`, ~70k calls, resumable) |
| 4 | ACS profiles for ZCTA, place, county, state and the nation |
| 5 | Wikidata city links; FEMA NRI (needs `cache\fema\NRI_Table_Counties.csv`) |

Run it, then `dotnet run` in the Migrations project (or `deploy.bat`).
