namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The demographic columns shared by <see cref="ZctaProfile"/>, <see cref="PlaceProfile"/> and
/// <see cref="CountyProfile"/>: ACS 5-year estimates. Percentages are 0-100. Any value can be null (the Census
/// Bureau suppresses estimates for small areas). Not an entity itself; the derived tables each carry the columns.
/// </summary>
public abstract class ProfileBase : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Survey = 20;
    }

    /// <summary>Survey and period, e.g. "acs5-2024" for the 2020-2024 ACS 5-year estimates.</summary>
    [MaxLength(MaxLengthValues.Survey)]
    [Required]
    public string Survey { get; set; } = string.Empty;

    public double? MedianAge { get; set; }

    public int? MedianHouseholdIncome { get; set; }

    /// <summary>90% margin of error of <see cref="MedianHouseholdIncome"/>.</summary>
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

    /// <summary>90% margin of error of the total population estimate.</summary>
    public int? PopulationMoe { get; set; }
}
