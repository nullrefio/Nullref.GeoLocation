namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'State' table.
/// </summary>
public class State : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Abbr = 2;
        public const int Description = 1000;
        public const int Name = 128;
        public const int Fips = 2;
        public const int CapitalCity = 100;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int StateId { get; internal set; }

    [MaxLength(MaxLengthValues.Abbr)]
    [Required]
    public string Abbr { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Description)]
    public string? Description { get; set; }

    [MaxLength(MaxLengthValues.Name)]
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>Two-digit state FIPS code.</summary>
    [MaxLength(MaxLengthValues.Fips)]
    public string? Fips { get; set; }

    /// <summary>Census Population Estimates, July 1 of <see cref="PopulationYear"/>.</summary>
    public int? Population { get; set; }

    public int? PopulationYear { get; set; }

    /// <summary>Land area summed over the state's counties (Census Gazetteer).</summary>
    public double? LandAreaSqMi { get; set; }

    [MaxLength(MaxLengthValues.CapitalCity)]
    public string? CapitalCity { get; set; }

    /// <summary>IANA time zones used in the state, most ZIPs first.</summary>
    public List<string>? TimeZones { get; set; }

    public override string ToString() => $"{Name} ({Abbr})";
}
