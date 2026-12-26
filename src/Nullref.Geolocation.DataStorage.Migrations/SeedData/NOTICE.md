# Seed data sources

`states.csv`, `cities.csv` and `zips.csv` in this folder are built from two
public sources, merged so every ZIP code GeoNames tracks is kept while
population/coordinates are upgraded to Census data wherever available:

1. **GeoNames** (base ZIP/city/state list - broadest coverage, includes
   PO-box-only and low-volume ZIPs that don't get their own ZCTA):
   - Postal codes: `US.zip` from
     https://download.geonames.org/export/zip/US.zip
   - Licensed [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) -
     attribution to geonames.org is required if this data (or a derivative)
     is redistributed.

2. **U.S. Census Bureau ZCTA data** (real per-ZIP population + precise
   centroids - used to overwrite GeoNames' values wherever a ZIP matches a
   Census ZCTA), via a public mirror:
   https://public.opendatasoft.com/explore/dataset/georef-united-states-of-america-zc-point
   - U.S. Census Bureau data is public domain (U.S. government work); no
     attribution is legally required, though citing the Census Bureau as
     the ultimate source is good practice.

City population in `cities.csv` is the sum of its ZIPs' Census population
(from source 2) where any of that city's ZIPs matched a ZCTA; otherwise it
falls back to GeoNames' `cities500` place-population extract, otherwise
`NULL`.

## Verified coverage

Confirmed by actually running the migration + seeder against a real
PostgreSQL 16 instance:

- 52 rows in `state` (50 states + DC + territories GeoNames publishes postal
  data for).
- 29,542 rows in `city`; 27,516 of them (~93%) have a known `population`.
- 40,979 rows in `zip`; **all** of them have `latitude`/`longitude`.
  32,966 of them (~80%) matched a Census ZCTA and carry real per-ZIP
  population + a Census-centroid lat/long; the remaining ~8,000 (low-volume
  ZIPs with no ZCTA of their own) keep GeoNames' population/coordinates.
  38,990 zip rows (~95%) have a non-null `population` overall.
- Spot-checked: ZIP `90210` resolves to Beverly Hills, CA at
  (34.10103, -118.41475), Census ZCTA population 19,314 (city-level
  `Beverly Hills` sums to 40,647 across all its ZIPs); `calc_distance`
  correctly ranks it as its own nearest neighbor and returns geographically
  sensible nearby ZIPs (90213, 90209, 90069, 90212, all within ~2 mi).
- These are postal/ZCTA centroids, not exact delivery-point coordinates -
  fine for "nearest ZIP" / lookup use cases, not for precision geocoding.
- Rows with no match in either source are seeded with a `NULL` population
  rather than a guessed value - `City.Population` / `Zip.Population` are
  nullable for exactly this reason.

## Regenerating

- Re-download GeoNames' `US.zip` (postal codes) and `cities500.zip`
  (city population fallback) from the URLs above.
- Re-download the Census ZCTA CSV from the OpenDataSoft URL above (semicolon-
  delimited; relevant columns: `zip_code`, `usps_city`, `stusps_code`,
  `population`, `geo_point_2d`).
- Re-run the same join (GeoNames as the base list; overwrite
  population/lat/long from the ZCTA file by ZIP code; recompute city
  population as the ZCTA-population sum per city/state, falling back to
  GeoNames' city population).

The importer (`Seeding/GeoDataSeeder.cs`) only cares about these column
positions - any regeneration just needs to match this shape:

- `states.csv`: `abbr,name`
- `cities.csv`: `name,state,population` (population may be blank)
- `zips.csv`: `zip,city,state,latitude,longitude,population` (latitude/longitude/population may be blank)
