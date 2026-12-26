namespace Nullref.Geolocation.LocationService;

/// <summary>
/// Display metadata for the data sources the DataBuilder records in a seed manifest (mirrors
/// Nullref.Geolocation.DataBuilder/sources.json: name, home URL, licence and required attribution). The vintage and
/// load date come from the <c>dataset_version</c> table.
/// </summary>
internal static class SourceCatalog
{
    public sealed record Entry(string Name, string Url, string License, string Attribution);

    public static readonly Dictionary<string, Entry> Entries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["geonames-us"] = new("GeoNames postal codes (US)", "https://download.geonames.org/export/zip/US.zip", "CC BY 4.0", "Postal code data from GeoNames (geonames.org), licensed CC BY 4.0."),
        ["geonames-cities500"] = new("GeoNames cities500", "https://download.geonames.org/export/dump/cities500.zip", "CC BY 4.0", "Place data from GeoNames (geonames.org), licensed CC BY 4.0."),
        ["ods-zcta"] = new("Census ZCTA points (OpenDataSoft mirror)", "https://public.opendatasoft.com/api/explore/v2.1/catalog/datasets/georef-united-states-of-america-zc-point/exports/csv", "Public domain (US Census Bureau)", ""),
        ["acs5"] = new("Census ACS 5-year 2020-2024", "https://api.census.gov/data/2024/acs/acs5", "Public domain", "This product uses the Census Bureau Data API but is not endorsed or certified by the Census Bureau."),
        ["dec2020"] = new("Census 2020 Decennial DHC", "https://api.census.gov/data/2020/dec/dhc", "Public domain", "This product uses the Census Bureau Data API but is not endorsed or certified by the Census Bureau."),
        ["popest-places"] = new("Census Population Estimates Vintage 2025: cities and towns", "https://www2.census.gov/programs-surveys/popest/datasets/2020-2025/cities/totals/sub-est2025.csv", "Public domain", ""),
        ["popest-counties"] = new("Census Population Estimates Vintage 2025: counties", "https://www2.census.gov/programs-surveys/popest/datasets/2020-2025/counties/totals/co-est2025-alldata.csv", "Public domain", ""),
        ["popest-states"] = new("Census Population Estimates Vintage 2025: states", "https://www2.census.gov/programs-surveys/popest/datasets/2020-2025/state/totals/NST-EST2025-alldata.csv", "Public domain", ""),
        ["popest-cbsa"] = new("Census Population Estimates Vintage 2025: metro/micro areas", "https://www2.census.gov/programs-surveys/popest/datasets/2020-2025/metro/totals/cbsa-est2025-alldata.csv", "Public domain", ""),
        ["hud-usps"] = new("HUD-USPS ZIP Code Crosswalk", "https://www.huduser.gov/hudapi/public/usps", "Public", "ZIP crosswalk data from HUD USER (HUD-USPS ZIP Code Crosswalk)."),
        ["gazetteer-zcta"] = new("Census Gazetteer 2026: ZCTAs", "https://www2.census.gov/geo/docs/maps-data/data/gazetteer/2026_Gazetteer/2026_Gaz_zcta_national.zip", "Public domain", ""),
        ["gazetteer-counties"] = new("Census Gazetteer 2026: counties", "https://www2.census.gov/geo/docs/maps-data/data/gazetteer/2026_Gazetteer/2026_Gaz_counties_national.zip", "Public domain", ""),
        ["gazetteer-place"] = new("Census Gazetteer 2026: places", "https://www2.census.gov/geo/docs/maps-data/data/gazetteer/2026_Gazetteer/2026_Gaz_place_national.zip", "Public domain", ""),
        ["gazetteer-cousubs"] = new("Census Gazetteer 2026: county subdivisions", "https://www2.census.gov/geo/docs/maps-data/data/gazetteer/2026_Gazetteer/2026_Gaz_cousubs_national.zip", "Public domain", ""),
        ["tiger-zcta-cb"] = new("Census cartographic boundary: ZCTA 2020, 1:500k", "https://www2.census.gov/geo/tiger/GENZ2020/shp/cb_2020_us_zcta520_500k.zip", "Public domain", ""),
        ["cbsa-delineation"] = new("OMB CBSA delineation file (July 2023)", "https://www2.census.gov/programs-surveys/metro-micro/geographies/reference-files/2023/delineation-files/list1_2023.xlsx", "Public domain", ""),
        ["bts-timezones"] = new("BTS NTAD time zones", "https://geodata.bts.gov/datasets/usdot::time-zones.geojson", "CC0 1.0", ""),
        ["usgs-epqs"] = new("USGS Elevation Point Query Service", "https://epqs.nationalmap.gov/v1/json", "Public domain", ""),
        ["wikidata"] = new("Wikidata (SPARQL)", "https://query.wikidata.org/sparql", "CC0 1.0", ""),
        ["fema-nri"] = new("FEMA National Risk Index (counties)", "https://hazards.fema.gov/nri/data-resources", "Public domain", ""),
    };
}
