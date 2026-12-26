namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'City' table.
/// </summary>
public class City : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 100;
        public const int State = 50;
        public const int PopulationSource = 30;
        public const int PlaceGeoid = 10;
        public const int PlaceType = 30;
        public const int CountyFips = 5;
        public const int CbsaCode = 5;
        public const int TimeZone = 50;
        public const int WikidataId = 20;
        public const int Url = 500;
        public const int Description = 500;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CityId { get; internal set; }

    [MaxLength(MaxLengthValues.Name)]
    public string? Name { get; set; }

    /// <summary>
    /// Official population of the Census place or county subdivision this city matches (NOT the sum of its
    /// ZIPs; see <see cref="PostalAreaPopulation"/>). NULL when the postal city name matches no Census place.
    /// </summary>
    public int? Population { get; set; }

    /// <summary>Year of <see cref="Population"/> (2025 for Vintage 2025 estimates, 2024 for ACS 2020-2024).</summary>
    public int? PopulationYear { get; set; }

    /// <summary>"popest-v2025" or "acs5-2024".</summary>
    [MaxLength(MaxLengthValues.PopulationSource)]
    public string? PopulationSource { get; set; }

    /// <summary>Sum of ZCTA populations over the ZIPs that use this postal city name ("everyone with a mailing address in...").</summary>
    public int? PostalAreaPopulation { get; set; }

    /// <summary>Census place GEOID (7 digits) or county subdivision GEOID (10 digits).</summary>
    [MaxLength(MaxLengthValues.PlaceGeoid)]
    public string? PlaceGeoid { get; set; }

    /// <summary>city, town, village, borough, township, CDP, ...</summary>
    [MaxLength(MaxLengthValues.PlaceType)]
    public string? PlaceType { get; set; }

    public double? LandAreaSqMi { get; set; }

    public double? DensityPerSqMi { get; set; }

    /// <summary>Census Gazetteer internal point of the place (or the mean of its ZIP points when unmatched).</summary>
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    /// <summary>County containing most of the city's ZIP area.</summary>
    [MaxLength(MaxLengthValues.CountyFips)]
    public string? CountyFips { get; set; }

    [MaxLength(MaxLengthValues.CbsaCode)]
    public string? CbsaCode { get; set; }

    /// <summary>IANA time zone of most of the city's ZIPs.</summary>
    [MaxLength(MaxLengthValues.TimeZone)]
    public string? TimeZone { get; set; }

    public double? ElevationFt { get; set; }

    /// <summary>Wikidata item id, e.g. "Q23556" (matched by GNIS feature id).</summary>
    [MaxLength(MaxLengthValues.WikidataId)]
    public string? WikidataId { get; set; }

    /// <summary>English Wikipedia article URL.</summary>
    [MaxLength(MaxLengthValues.Url)]
    public string? WikipediaUrl { get; set; }

    /// <summary>Official website (Wikidata).</summary>
    [MaxLength(MaxLengthValues.Url)]
    public string? Website { get; set; }

    /// <summary>One-line English description from Wikidata, e.g. "capital of Georgia, United States".</summary>
    [MaxLength(MaxLengthValues.Description)]
    public string? Description { get; set; }

    public bool? IsCountySeat { get; set; }

    [MaxLength(MaxLengthValues.State)]
    public string? State { get; set; }

    public override string ToString() => $"{Name}, {State}";
}
