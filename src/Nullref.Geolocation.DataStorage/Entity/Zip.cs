namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'Zip' table.
/// </summary>
public class Zip : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int City = 50;
        public const int Name = 10;
        public const int State = 50;
        public const int Zcta = 5;
        public const int CityName = 100;
        public const int CountyFips = 5;
        public const int CbsaCode = 5;
        public const int CongressionalDistrict = 10;
        public const int TimeZone = 50;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ZipId { get; internal set; }

    [MaxLength(MaxLengthValues.City)]
    [Required]
    public string City { get; set; } = string.Empty;

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    [MaxLength(MaxLengthValues.Name)]
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Census ACS 5-year estimate for this ZIP's ZCTA. NULL for ZIPs that are not a ZCTA (PO-box, unique,
    /// military): those have no residents of their own - see <see cref="ParentZcta"/>.
    /// </summary>
    public int? Population { get; set; }

    /// <summary>Last year of the ACS 5-year period behind <see cref="Population"/> (2024 = 2020-2024).</summary>
    public int? PopulationYear { get; set; }

    /// <summary>ACS margin of error (90% confidence) of <see cref="Population"/>.</summary>
    public int? PopulationMoe { get; set; }

    /// <summary>2020 Decennial Census count (exact, not an estimate).</summary>
    public int? Population2020 { get; set; }

    /// <summary>This ZIP's own ZCTA code, or null when the ZIP has no ZCTA.</summary>
    [MaxLength(MaxLengthValues.Zcta)]
    public string? Zcta { get; set; }

    /// <summary>For ZIPs that are not a ZCTA: the ZCTA that contains the ZIP's point.</summary>
    [MaxLength(MaxLengthValues.Zcta)]
    public string? ParentZcta { get; set; }

    /// <summary>True when the ZIP is a ZCTA with population greater than zero.</summary>
    public bool? IsResidential { get; set; }

    /// <summary>USPS preferred city name for this ZIP (HUD-USPS crosswalk).</summary>
    [MaxLength(MaxLengthValues.CityName)]
    public string? UspsCity { get; set; }

    /// <summary>The GeoNames city name, kept when it differs from <see cref="City"/>.</summary>
    [MaxLength(MaxLengthValues.CityName)]
    public string? AlternateCity { get; set; }

    [MaxLength(MaxLengthValues.State)]
    [Required]
    public string State { get; set; } = string.Empty;

    /// <summary>
    /// Not a database column. Populated in memory when resolving a location so callers
    /// can distinguish the source country of a match.
    /// </summary>
    [NotMapped]
    public string? Country { get; set; }

    /// <summary>Land area of the ZIP's ZCTA (Census Gazetteer). NULL for non-ZCTA ZIPs.</summary>
    public double? LandAreaSqMi { get; set; }

    public double? WaterAreaSqMi { get; set; }

    /// <summary>Population per square mile of land (computed: <see cref="Population"/> / <see cref="LandAreaSqMi"/>).</summary>
    public double? DensityPerSqMi { get; set; }

    /// <summary>Primary county: the county with the highest residential address ratio (else total ratio). See zip_county for all of them.</summary>
    [MaxLength(MaxLengthValues.CountyFips)]
    public string? CountyFips { get; set; }

    /// <summary>Primary metro/micro area (CBSA) code.</summary>
    [MaxLength(MaxLengthValues.CbsaCode)]
    public string? CbsaCode { get; set; }

    /// <summary>Primary congressional district, e.g. "TX-07" ("AK-AL" for at-large). See zip_congressional_district for all.</summary>
    [MaxLength(MaxLengthValues.CongressionalDistrict)]
    public string? CongressionalDistrict { get; set; }

    /// <summary>The Congress the district lines belong to (e.g. 119).</summary>
    public int? Congress { get; set; }

    /// <summary>IANA time zone, e.g. "America/Chicago".</summary>
    [MaxLength(MaxLengthValues.TimeZone)]
    public string? TimeZone { get; set; }

    /// <summary>Standard-time UTC offset in minutes (Chicago = -360).</summary>
    public int? UtcOffsetStd { get; set; }

    public bool? ObservesDst { get; set; }

    /// <summary>Elevation in feet from the USGS Elevation Point Query Service.</summary>
    public double? ElevationFt { get; set; }

    /// <summary>PostGIS point (SRID 4326, lon/lat) built from <see cref="Latitude"/>/<see cref="Longitude"/> after each seed.</summary>
    public NetTopologySuite.Geometries.Point? Geom { get; set; }

    /// <summary>
    /// Not a database column. Used by the free-text lookup to carry the matched city's population while it
    /// orders candidate cities, without confusing it with the ZIP's own <see cref="Population"/>.
    /// </summary>
    [NotMapped]
    public int? CityPopulation { get; set; }

    public override string ToString() => $"{City}, {State} {Name}";
}
