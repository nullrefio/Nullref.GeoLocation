# GeoLocation data augmentation plan (USA only, free sources)

Status: approved 2026-10-29, implementation in progress (one commit per step).

Decisions (section 8, answered 2026-10-29):
1. PostGIS: adopt.
2. Boundary data: downloaded at deploy/migrate time, not stored in git.
3. PO-box ZIPs in radius results: keep (no behaviour change).
4. Congressional districts: use whatever HUD publishes.
5. Credentials: `CENSUS_API_KEY` and `HUD_API_TOKEN` are read from the environment by the DataBuilder.
6. **All downloaded and generated data lives outside git in `D:\geo`** (override with `GEO_DATA_DIR`):
   `D:\geo\cache` (raw downloads), `D:\geo\seed` (built CSVs + `manifest.json`), `D:\geo\boundaries`.
   `deploy.bat` and the Docker install copy `D:\geo\seed` into the migrations publish output.

Goal: fix the population figures, then turn geolookup.cc from a ZIP/city/state lookup into a
ZIP, city and county profile, using only free, public US sources. Every change is additive to the
public API, so existing consumers of `IGeoLocationService` and the `ApiClient` NuGet package
keep working.

Out of scope (decided): simplemaps, USPS Web Tools / USPS APIs, commercial ZIP databases, and
anything outside the US (states, DC and the territories already in the data stay; no new countries).

---

## 1. What is wrong with population today

Measured against `SeedData/zips.csv` and `cities.csv`:

| Problem | Evidence | Cause |
|---|---|---|
| ZIP populations sum to **~2.48 billion** (about 7x the US) | `awk` sum of `zips.csv` column 6 | ~8,000 ZIPs with no Census ZCTA (PO-box, unique, military) fell back to GeoNames' **city/metro** population instead of none |
| PO-box ZIPs carry whole-city or metro counts | `30301` Atlanta = 510,823; `31199` "Atl" = 4,610,032; `33447` Delray Beach = 5,288,796; `73301` Austin = 974,447 | same fallback; those ZIPs have no residents of their own |
| City population is "postal area", not the city | Houston TX = 3,195,984 (the city itself is ~2.4M); Atlanta GA = 1,003,005 (city ~0.5M); New York NY = 1,621,398 (that's Manhattan only) | `cities.csv` sums ZCTA population across every ZIP whose **USPS city name** matches, which pulls in unincorporated suburbs that use the city's mailing name |
| ZCTA population vintage is unknown | OpenDataSoft mirror, vintage not recorded in NOTICE.md | mirror |
| Some ZIP rows have bad city names and coarse coordinates | city names `Atl`, `Atlanta Bmc`; 1,079 rows with 1-2 decimal lat/long | GeoNames raw values for non-ZCTA ZIPs |
| Ordering by population will put NULLs first | `OrderByDescending(x => x.Population)` translated to SQL `ORDER BY population DESC` puts NULLs first in PostgreSQL | not visible yet because few rows are NULL, but it will be once PO-box ZIPs correctly get NULL |

### Population model after the fix

Three different numbers, each labelled with source and year, never mixed:

1. **ZIP (ZCTA) population**: ACS 5-year 2020-2024 `B01003_001E` for every ZIP that is a ZCTA.
   ZIPs that are not ZCTAs get `population = NULL` and a `parent_zcta` (the ZCTA polygon their
   point falls in), so callers can still show "area population" if they want it.
   Also store the 2020 Decennial count (`P1_001N`, exact count, not an estimate) as `population_2020`.
2. **City (Census place) population**: Census Vintage 2025 estimates (`POPESTIMATE2025`, July 1
   2025) for incorporated places and minor civil divisions (towns/townships, NYC boroughs).
   Unincorporated communities (Census Designated Places) are not in the annual estimates, so they
   use ACS 2020-2024 place-level `B01003_001E`.
3. **Postal-area population**: the old "sum of ZCTAs by USPS city name" figure, kept as
   `city.postal_area_population` and labelled as such, because it is useful ("everyone with a
   Houston mailing address") but is not the city's population.

County, metro (CBSA) and state populations come from the matching Vintage 2025 estimate files.

---

## 2. Sources (all free; all US government or CC0 except GeoNames, already in use)

| # | Source | What we take | License / terms | Access | Refresh |
|---|---|---|---|---|---|
| S1 | GeoNames postal codes `US.zip` (existing) | base ZIP list incl. PO-box/unique ZIPs | CC BY 4.0, attribution required | direct download | yearly check |
| S2 | Census ACS 5-year, 2020-2024 (released Jan 2026) | ZCTA, place, county: population + demographics | public domain; Census API terms require the notice "This product uses the Census Bureau Data API but is not endorsed or certified by the Census Bureau." | `https://api.census.gov/data/2024/acs/acs5`, free key from `https://api.census.gov/data/key_signup.html` | annual (normally December) |
| S3 | Census 2020 Decennial DHC | ZCTA / place exact 2020 counts (`P1_001N`) | public domain | `https://api.census.gov/data/2020/dec/dhc` | static |
| S4 | Census Population Estimates, Vintage 2025 | city/town (`sub-est2025.csv`), county, CBSA, state totals | public domain | `https://www2.census.gov/programs-surveys/popest/datasets/2020-2025/cities/totals/sub-est2025.csv`; county/state/CBSA files under the same `2020-2025/` tree (confirm exact names: `counties/totals/co-est2025-alldata.csv`, `state/totals/NST-EST2025-alldata.csv`, `metro/totals/cbsa-est2025-alldata.csv` follow prior vintages' pattern) | annual (May/June) |
| S5 | HUD-USPS ZIP Crosswalk (API) | ZIP to county, tract, CBSA, county subdivision, congressional district, with residential/business/other/total address ratios; **USPS preferred city + state per ZIP** | public | `https://www.huduser.gov/hudapi/public/usps?type=N&query=All` with `Authorization: Bearer <token>` (free HUD USER account, register for the crosswalk dataset). Types: 1 zip-tract, 2 zip-county, 3 zip-cbsa, 5 zip-cd, 11 zip-countysub | quarterly |
| S6 | Census Gazetteer 2026 | land/water area + internal point for ZCTAs, counties, places, county subdivisions, 120th Congress districts; place GNIS id (`ANSICODE`) and legal type | public domain | `https://www2.census.gov/geo/docs/maps-data/data/gazetteer/2026_Gazetteer/2026_Gaz_{zcta,counties,place,cousubs,120CDs}_national.zip` (pipe-delimited) | annual |
| S7 | Census TIGER/Line + cartographic boundaries | ZCTA polygons (`ZCTA520`) for maps and point-in-polygon; optional place/county polygons | public domain | full detail: `https://www2.census.gov/geo/tiger/TIGER2025/ZCTA520/` (use the newest TIGER year available); simplified: `https://www2.census.gov/geo/tiger/GENZ2020/shp/cb_2020_us_zcta520_500k.zip` | annual (ZCTA shapes only change each decennial) |
| S8 | OMB/Census CBSA delineation file (July 2023) | CBSA code to name, metro vs micro, CSA, central vs outlying county | public domain | `https://www2.census.gov/programs-surveys/metro-micro/geographies/reference-files/2023/delineation-files/list1_2023.xlsx` | when OMB revises |
| S9 | BTS NTAD Time Zones | time zone polygons | CC0 1.0 | `https://catalog.data.gov/dataset/time-zones` (GeoJSON / shapefile / GeoPackage); last updated 2026-06-28 | yearly check |
| S10 | USGS Elevation Point Query Service (EPQS) | elevation (ft) at each ZIP and place point | public domain | `https://epqs.nationalmap.gov/v1/json?x={lon}&y={lat}&wkid=4326&units=Feet` (one call per point; throttle and cache) | static |
| S11 | Wikidata | city/place: short description, Wikipedia link, official website, county-seat flag, inception | CC0 (Wikidata itself). Commons images have their own licenses, so **no images in v1** | SPARQL `https://query.wikidata.org/sparql`, join on GNIS id (`P590`) = Gazetteer `ANSICODE`; send a descriptive `User-Agent` | yearly |
| S12 | FEMA National Risk Index | county (and tract) composite risk + per-hazard ratings, 18 hazards | public domain | CSV from `https://hazards.fema.gov/nri/data-resources`. FEMA moved NRI data into its Resilience Analysis and Planning Tool on 2025-12-15 and pulled some loss tables in 2025; **confirm the CSV is still downloadable before starting this phase** | irregular |

Not used: Wikipedia article text (CC BY-SA would make our text share-alike); timezone-boundary-builder
(ODbL share-alike; the BTS CC0 data covers the US).

---

## 3. Architecture changes

### 3.1 New project: `Nullref.Geolocation.DataBuilder` (console, in the .slnx)

Downloads sources, joins and validates them, and writes the seed files the Migrations project
loads. It replaces the one-off, undocumented script that produced today's CSVs, so every rebuild
is reproducible.

- `sources.json`: every source's URL, vintage, expected checksum/size, and license line. NOTICE.md
  is generated from it.
- Secrets via environment / user-secrets: `CENSUS_API_KEY`, `HUD_API_TOKEN`.
- Raw downloads cached under `.data-cache/` (gitignored) so reruns are offline.
- Spatial joins (point in ZCTA, point in time zone) done here with NetTopologySuite, so seed
  files are flat CSV and the build does not need a database.
- Output: `SeedData/*.csv` (+ `*.csv.gz` for large ones) and `SeedData/manifest.json`
  (dataset name, source vintages, row count, SHA-256).
- **Validation gates** (build fails if any trips; see section 6).

### 3.2 Seeder: versioned reloads instead of "skip if any state rows"

Today `GeoDataSeeder` exits if `state` has rows, so new data can never reach production.

- New table `dataset_version (dataset, version_hash, source_vintages, row_count, loaded_at)`.
- On each run, compare `manifest.json` to `dataset_version`; for each changed dataset:
  `COPY` into an unlogged `staging_<table>`, then upsert into the real table **by natural key**
  (`zip.name`, `(city.name, city.state)`, `state.abbr`, `county.fips`...) inside one transaction,
  and delete (or mark `is_active = false`) rows no longer present.
- Upsert by natural key keeps `ZipId`/`CityId` stable, because they are exposed as `ZipInfo.Id`
  and consumers may have stored them. Needs unique indexes on the natural keys (current data has
  no duplicate ZIP codes).
- Still idempotent and safe to run on every deploy.

### 3.3 PostGIS (recommended)

Needed for: ZIP boundary GeoJSON for maps, and point-in-polygon for `zip/coordinates` (today it
returns the nearest centroid, which is wrong near ZIP borders).

- Production: change `deploy/docker-compose.yml` from `postgres:18-alpine` to the matching
  `postgis/postgis` 18 image (same major version, so the `pgdata18` volume is reused; confirm
  the exact tag on Docker Hub). The geolocation Postgres is its own container on the
  server, so other apps there are unaffected.
- Local: install PostGIS for the local PostgreSQL 18 (Stack Builder on Windows).
- Migration: `CREATE EXTENSION IF NOT EXISTS postgis;` + `Npgsql.EntityFrameworkCore.PostgreSQL.NetTopologySuite`.
- Boundaries: load the simplified `cb_2020_us_zcta520_500k` (~33.8k polygons). Store as
  `geometry(MultiPolygon, 4326)` with a GiST index, plus a pre-simplified copy for map display.
- Without PostGIS: skip boundaries/maps, keep nearest-centroid lookups, and do all spatial joins in
  the DataBuilder only. Everything else in this plan still works.

---

## 4. Schema changes (snake_case, all new columns nullable)

### `zip` (existing): add
- `zcta` (varchar 5): own ZCTA code, or null
- `parent_zcta` (varchar 5): for non-ZCTA ZIPs, the ZCTA containing their point
- `is_residential` (bool): true when the ZIP is a ZCTA with population > 0
- `population` now means ACS ZCTA estimate only; add `population_year`, `population_moe`,
  `population_2020`
- `land_area_sqmi`, `water_area_sqmi`, `density_per_sqmi` (computed)
- `county_fips` (primary county = highest residential ratio, else total ratio)
- `cbsa_code`
- `congressional_district` (e.g. `TX-07`) + `congress` (119/120)
- `time_zone` (IANA, e.g. `America/Chicago`), `utc_offset_std` (minutes), `observes_dst`
- `elevation_ft`
- `usps_city` (HUD preferred city, replaces GeoNames name when they differ; GeoNames name kept
  as an alternate)
- `geom` (point) and, in table `zcta_boundary`, the polygon

### `city` (existing): add
- `place_geoid` (7-digit Census place, or county-subdivision GEOID for towns/boroughs)
- `place_type` (`city`, `town`, `village`, `borough`, `CDP`, ...)
- `population` now means official place population; add `population_year`, `population_source`
  (`popest-v2025` | `acs5-2024`), `postal_area_population`
- `land_area_sqmi`, `density_per_sqmi`, `latitude`, `longitude` (Gazetteer internal point)
- `county_fips`, `cbsa_code`, `time_zone`, `elevation_ft`
- `wikidata_id`, `wikipedia_url`, `website`, `description` (Wikidata), `is_county_seat`

### `state` (existing): add
- `fips`, `population`, `population_year`, `land_area_sqmi`, `capital_city`, `time_zones` (list)

### New tables
- `county (fips PK, name, state, population, population_year, land_area_sqmi, latitude, longitude, cbsa_code, nri_risk_rating, nri_risk_score, ...)`
- `cbsa (code PK, title, type metro|micro, csa_code, csa_title, population, population_year)`
- `zip_county (zip, county_fips, res_ratio, bus_ratio, oth_ratio, tot_ratio)`: a ZIP can span counties
- `zip_congressional_district (zip, district, congress, res_ratio, tot_ratio)`
- `zcta_profile (zcta PK, survey 'acs5-2024', median_age, median_household_income, per_capita_income, median_home_value, median_gross_rent, households, housing_units, owner_occupied_pct, bachelors_or_higher_pct, poverty_pct, unemployment_pct)`, same shape for `place_profile` and `county_profile`
- `zcta_boundary (zcta PK, geom, geom_simplified)`
- `county_hazard (county_fips, hazard, risk_rating, risk_score)` (phase 5)
- `dataset_version` (section 3.2)

ACS variables (B-tables, one API call per geography level):
`B01003_001E` population, `B01002_001E` median age, `B19013_001E` median household income,
`B19301_001E` per-capita income, `B25077_001E` median home value, `B25064_001E` median gross rent,
`B11001_001E` households, `B25001_001E` housing units, `B25003_002E/_001E` owner-occupied share,
`B15003_022E..025E / B15003_001E` bachelor's or higher, `B17001_002E / B17001_001E` poverty,
`B23025_005E / B23025_003E` unemployment. Store margins of error for population and income;
suppress values where the ACS returns a negative sentinel (e.g. -666666666).

---

## 5. Phases

Each phase ships end to end: DataBuilder, schema/seed, service, API, client package, website.
Sizes are relative (S, M, L).

### Phase 0: Foundations (M)
1. Create `Nullref.Geolocation.DataBuilder`; port today's GeoNames + ZCTA join into it so it
   reproduces the current CSVs byte-for-byte (proves the pipeline before changing data).
2. `sources.json`, `.data-cache/`, generated NOTICE.md, `manifest.json`.
3. Seeder rework (3.2) + `dataset_version` table + unique natural-key indexes.
4. Decide PostGIS (3.3); if yes, switch images and add the extension migration.
5. Fix the NULL ordering in `GeoLocationService` (`OrderBy(x => x.Population == null).ThenByDescending(x => x.Population)`
   or `EF.Functions` NULLS LAST) before any population becomes NULL.

### Phase 1: Correct population (S-M, highest priority)
1. ZCTA population from ACS 2020-2024 (S2) and 2020 counts (S3); ZIPs without a ZCTA get NULL.
2. `parent_zcta` for non-ZCTA ZIPs (point in ZCTA polygon; nearest ZCTA centroid as fallback).
3. City population: match each postal city (name + state) to a Census place or county
   subdivision from `sub-est2025.csv`:
   - normalize names (strip the legal suffix Census appends, e.g. `Houston city` -> `Houston`;
     `St.` <-> `Saint`; `Ft.` <-> `Fort`; diacritics; `Township` vs `Twp`)
   - prefer incorporated place (SUMLEV 162), then consolidated city (170), then county
     subdivision (061; covers New England towns and NYC boroughs, so `Brooklyn, NY` gets Brooklyn
     borough's figure), then CDP via ACS place data
   - if several match, pick the one whose Gazetteer point is nearest to the city's ZIP centroids
   - unmatched postal names (e.g. Queens neighbourhoods like Flushing) get `population = NULL`
     and keep `postal_area_population`
4. State, county, CBSA populations from Vintage 2025 files (county and CBSA tables arrive in
   Phase 2, but load the numbers here).
5. Fix city names from HUD's USPS preferred city (S5), e.g. `Atl` -> `Atlanta`.
6. API: `ZipInfo` gains `Population`, `PopulationYear`, `IsResidential`, `ParentZcta`;
   `StateInfo` gains `Population`. Website result card shows ZIP population with its source/year,
   and "PO box / non-residential ZIP" instead of a number for those.

### Phase 2: County, metro, area, density (M)
1. HUD zip-county, zip-cbsa, zip-countysub (S5) -> `zip_county`, `zip.county_fips`, `zip.cbsa_code`.
2. Counties and CBSA names (S6, S8); county/CBSA populations (S4).
3. Gazetteer land/water area for ZCTAs, places, counties (S6) -> area + density.
4. API: `ZipInfo` gains `County`, `CountyFips`, `Metro`, `LandAreaSqMi`, `Density`; new
   `GET /api/v1/location/county/{fips}`, `GET /api/v1/location/counties?state=TX`,
   `GET /api/v1/location/metro/{cbsa}`, `GET /api/v1/location/zip/{zip}/counties` (with ratios).
5. Website: county and metro shown on results; states page gains population and county count;
   new county page.

### Phase 3: Boundaries, time zone, elevation, congressional district (M-L)
1. ZCTA polygons (S7) into `zcta_boundary` (PostGIS).
2. `GetZipFromCoordinates`: point-in-polygon first, then nearest centroid fallback; response
   gains `MatchMethod` (`exact` | `polygon` | `nearest`). Keep `isExact` behaviour unchanged.
3. Time zone per ZIP/place: point in BTS polygons (S9), mapped to IANA names with a small
   state + zone lookup table (e.g. Arizona outside the Navajo Nation -> `America/Phoenix`, no DST;
   Hawaii, Alaska/Aleutian, Puerto Rico, Guam, etc.); `observes_dst` from the same table.
4. Elevation per ZIP and place point from EPQS (S10): ~41k + ~30k calls, run once, throttled
   (e.g. 5/s), cached in `.data-cache/`, retried on failure; re-run only for new points.
5. Congressional district from HUD zip-cd (S5), stored with the Congress number. Several states
   redrew districts in 2025-2026 and the 2026 Gazetteer already has 120th Congress districts, so
   check which Congress HUD's current quarter reflects; if it lags, compute from TIGER 120th CD
   polygons instead.
6. API: new `GET /api/v1/location/zip/{zip}/boundary` (GeoJSON, simplified); `ZipInfo` gains
   `TimeZone`, `UtcOffset`, `ObservesDst`, `ElevationFt`, `CongressionalDistrict`.
7. Website: map on the ZIP result (Leaflet + OpenStreetMap tiles, both free; follow the OSM tile
   usage policy and show its attribution) with the ZIP outline and radius results; local time shown.

### Phase 4: Demographic profile (M)
1. ACS 2020-2024 profile variables (section 4) for ZCTAs, places and counties.
2. API: `GET /api/v1/location/zip/{zip}/profile`, `GET /api/v1/location/city/profile?city=&state=`,
   `GET /api/v1/location/county/{fips}/profile`. Every value carries survey + year, and MOE where stored.
3. Website: ZIP profile page `/zip/:zip`, city page `/city/:state/:city` (shareable URLs, same
   pattern as `/lookup`), with values shown next to state and national figures.
   Small ZCTAs have large margins of error: show "+/-" or hide values whose MOE exceeds a threshold.

### Phase 5: City enrichment and hazards (S-M)
1. Wikidata (S11) by GNIS id: description (fills the `Description` idea), Wikipedia link,
   official website, county seat. No images in v1.
2. FEMA NRI (S12), if still downloadable: county composite rating + top 3 hazards.
3. API/website: city page and county page show these, with links out via `ExternalLink`.

### Phase 6: Sources page and refresh routine (S)
1. `GET /api/v1/location/sources`: reads `dataset_version` and returns each dataset's source,
   vintage, license and load date.
2. Website `/sources` page + footer links: GeoNames CC BY 4.0 attribution (required), the Census
   API notice (required), OSM attribution, and "Census/HUD/BTS/USGS/FEMA data: public domain".
3. Refresh routine (document in AGENTS.md): HUD quarterly; ACS each December; Vintage estimates
   each May/June; Gazetteer/TIGER yearly; DataBuilder -> commit SeedData -> `deploy.bat`.
   Can later become a scheduled job that opens a PR when a source's vintage changes.

---

## 6. Validation gates (DataBuilder fails on any)

Population
- Sum of ZCTA populations within 1% of the ACS 2020-2024 national total (one more API call).
- No ZIP population above 200,000; no non-ZCTA ZIP with a population.
- Top 25 cities by population match the Vintage 2025 ranking file (`SUB-IP-EST2025-ANNRNK.xlsx`).
- Each state's population equals its Vintage 2025 state total.
- Spot checks pinned in tests: `30301` has NULL population and a parent ZCTA; `Houston, TX`
  equals the Vintage 2025 figure for "Houston city"; `New York, NY` equals "New York city";
  `Brooklyn, NY` equals Brooklyn borough; `90210` equals its ACS ZCTA value.

Coverage
- Every ZIP has state, county, time zone and coordinates; >= 99% of ZCTA ZIPs have area and
  ACS profile; >= 75% of cities with residents have a matched place (many USPS names are neighbourhoods Census does not list; review the unmatched list).
- Row counts within +/-2% of the previous build unless the source vintage changed (catches broken
  downloads).

Integration
- `ApiSpecTest` regenerates `generated/swagger.json`; NSwag client rebuilt; website
  `npm run api:types` and `npm run verify` pass.
- New `ApiGateway.Tests` cases against a seeded test database for each new endpoint.

---

## 7. Compatibility and rollout

- All `ZipInfo`/`StateInfo` changes are new nullable properties; no renames, no removed fields.
  `Population` changing meaning for PO-box ZIPs (now NULL) is the one visible behaviour change:
  call it out in the NuGet release notes.
- Bump the ApiClient package (date-based version as today) per phase.
- Roll out per phase: local Postgres -> Docker local (`docker\install.ps1 -Migrate`) -> production
  via `deploy.bat`. Take a `pg_dump` of production before the first versioned reseed.
- Swagger UI stays public; new endpoints are read-only.
- Radius search already lacks paging (known gap); add `skip/take` before the map makes large
  radius queries common.

---

## 8. Decisions needed from you

1. **PostGIS**: adopt (recommended; enables maps and accurate coordinate lookup) or stay on plain
   Postgres and drop boundaries?
2. **Boundary data in git**: simplified ZCTA polygons as a gzipped seed file (~30-50 MB, Git LFS)
   vs downloaded by the migrations job at deploy time.
3. **PO-box ZIPs in radius results**: keep (current behaviour) or hide `is_residential = false`
   ZIPs by default with an opt-in flag. Many PO-box ZIPs share a city's centre point and pad results.
4. **Congressional districts**: show 120th Congress lines as soon as available, or stay on
   whatever HUD publishes.
5. **HUD account and Census API key**: both free; needed before Phase 1 (HUD for city names,
   Census key for ACS).

Suggested order if you want the quickest visible win: Phase 0 steps 1-3 and 5, then Phase 1.
That alone fixes every population number on the site.
