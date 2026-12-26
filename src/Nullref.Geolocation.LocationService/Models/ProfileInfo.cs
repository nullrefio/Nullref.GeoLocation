namespace Nullref.Geolocation.LocationService.Models;

/// <summary>
/// ACS 5-year demographic estimates for an area. Percentages are 0-100. Any value can be null: the Census Bureau
/// suppresses estimates for small areas. Margins of error are 90% and only stored for population and income.
/// </summary>
public class ProfileInfo : IModel
{
    /// <summary>Survey and period, e.g. "acs5-2024" (the 2020-2024 ACS 5-year estimates).</summary>
    public string? Survey { get; set; }

    public double? MedianAge { get; set; }

    public int? MedianHouseholdIncome { get; set; }

    public int? MedianHouseholdIncomeMoe { get; set; }

    public int? PerCapitaIncome { get; set; }

    public int? MedianHomeValue { get; set; }

    public int? MedianGrossRent { get; set; }

    public int? Households { get; set; }

    public int? HousingUnits { get; set; }

    public double? OwnerOccupiedPct { get; set; }

    public double? BachelorsOrHigherPct { get; set; }

    public double? PovertyPct { get; set; }

    public double? UnemploymentPct { get; set; }

    public int? PopulationMoe { get; set; }
}

/// <summary>The profile of a ZIP (ZCTA), place or county, with the state and national figures to compare it to.</summary>
public class AreaProfile : IModel
{
    /// <summary>"zcta", "place" or "county".</summary>
    public string? Level { get; set; }

    /// <summary>The ZCTA, place GEOID or county FIPS code the profile belongs to.</summary>
    public string? Key { get; set; }

    public string? Name { get; set; }

    /// <summary>State abbreviation of the area, when known.</summary>
    public string? State { get; set; }

    public ProfileInfo? Profile { get; set; }

    /// <summary>The profile of the area's state, for comparison.</summary>
    public ProfileInfo? StateProfile { get; set; }

    /// <summary>The profile of the United States, for comparison.</summary>
    public ProfileInfo? National { get; set; }
}
