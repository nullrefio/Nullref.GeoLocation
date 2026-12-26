using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder;

/// <summary>
/// The output datasets. Column names are the PostgreSQL column names (snake_case) so the seeder can COPY a CSV
/// straight into a staging table. The phase number says which plan phase introduced each column; a build at
/// phase N writes only columns with phase &lt;= N.
/// </summary>
public static class Schema
{
    public const int LatestPhase = 6;

    public static Table State() => new("state", "state", ["abbr"], 10,
        ("abbr", 0), ("name", 0),
        ("fips", 1), ("population", 1), ("population_year", 1),
        ("land_area_sq_mi", 2), ("capital_city", 2),
        ("time_zones", 3));

    public static Table Cbsa() => new("cbsa", "cbsa", ["code"], 15,
        ("code", 2), ("title", 2), ("type", 2), ("csa_code", 2), ("csa_title", 2),
        ("population", 2), ("population_year", 2));

    public static Table County() => new("county", "county", ["fips"], 16,
        ("fips", 2), ("name", 2), ("state", 2), ("population", 2), ("population_year", 2),
        ("land_area_sq_mi", 2), ("water_area_sq_mi", 2), ("latitude", 2), ("longitude", 2), ("cbsa_code", 2),
        ("nri_risk_rating", 5), ("nri_risk_score", 5));

    public static Table City() => new("city", "city", ["name", "state"], 20,
        ("name", 0), ("state", 0), ("population", 0),
        ("population_year", 1), ("population_source", 1), ("postal_area_population", 1),
        ("place_geoid", 1), ("place_type", 1),
        ("land_area_sq_mi", 2), ("density_per_sq_mi", 2), ("latitude", 2), ("longitude", 2),
        ("county_fips", 2), ("cbsa_code", 2),
        ("time_zone", 3), ("elevation_ft", 3),
        ("wikidata_id", 5), ("wikipedia_url", 5), ("website", 5), ("description", 5), ("is_county_seat", 5));

    public static Table Zip() => new("zip", "zip", ["name"], 30,
        ("name", 0), ("city", 0), ("state", 0), ("latitude", 0), ("longitude", 0), ("population", 0),
        ("population_year", 1), ("population_moe", 1), ("population2020", 1),
        ("zcta", 1), ("parent_zcta", 1), ("is_residential", 1), ("usps_city", 1), ("alternate_city", 1),
        ("land_area_sq_mi", 2), ("water_area_sq_mi", 2), ("density_per_sq_mi", 2),
        ("county_fips", 2), ("cbsa_code", 2),
        ("congressional_district", 3), ("congress", 3),
        ("time_zone", 3), ("utc_offset_std", 3), ("observes_dst", 3), ("elevation_ft", 3));

    public static Table ZipCounty() => new("zip_county", "zip_county", ["zip", "county_fips"], 40,
        ("zip", 2), ("county_fips", 2), ("res_ratio", 2), ("bus_ratio", 2), ("oth_ratio", 2), ("tot_ratio", 2));

    public static Table ZipCongressionalDistrict() => new("zip_congressional_district", "zip_congressional_district",
        ["zip", "district", "congress"], 41,
        ("zip", 3), ("district", 3), ("congress", 3), ("res_ratio", 3), ("tot_ratio", 3));

    private static readonly (string, int)[] ProfileColumns =
    [
        ("survey", 4), ("median_age", 4), ("median_household_income", 4), ("median_household_income_moe", 4),
        ("per_capita_income", 4), ("median_home_value", 4), ("median_gross_rent", 4), ("households", 4),
        ("housing_units", 4), ("owner_occupied_pct", 4), ("bachelors_or_higher_pct", 4), ("poverty_pct", 4),
        ("unemployment_pct", 4), ("population_moe", 4),
    ];

    public static Table ZctaProfile() => new("zcta_profile", "zcta_profile", ["zcta"], 50,
        [("zcta", 4), .. ProfileColumns]);

    public static Table PlaceProfile() => new("place_profile", "place_profile", ["place_geoid"], 51,
        [("place_geoid", 4), .. ProfileColumns]);

    public static Table CountyProfile() => new("county_profile", "county_profile", ["county_fips"], 52,
        [("county_fips", 4), .. ProfileColumns]);

    /// <summary>One row per state plus 'US' for the nation: the comparison figures shown next to a place's profile.</summary>
    public static Table StateProfile() => new("state_profile", "state_profile", ["state_abbr"], 53,
        [("state_abbr", 4), .. ProfileColumns]);

    public static Table CountyHazard() => new("county_hazard", "county_hazard", ["county_fips", "hazard"], 60,
        ("county_fips", 5), ("hazard", 5), ("risk_rating", 5), ("risk_score", 5));
}
