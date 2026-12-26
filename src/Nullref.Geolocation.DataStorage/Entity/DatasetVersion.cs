namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'DatasetVersion' table: one row per seeded dataset recording which build of it is loaded.
/// The migrations job compares the seed folder's manifest.json hashes against this table and reloads only
/// datasets that changed. Also read by the sources endpoint.
/// </summary>
public class DatasetVersion : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Dataset = 100;
        public const int VersionHash = 64;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int DatasetVersionId { get; internal set; }

    /// <summary>Dataset name from manifest.json, e.g. "zip".</summary>
    [MaxLength(MaxLengthValues.Dataset)]
    [Required]
    public string Dataset { get; set; } = string.Empty;

    /// <summary>SHA-256 of the loaded seed file.</summary>
    [MaxLength(MaxLengthValues.VersionHash)]
    [Required]
    public string VersionHash { get; set; } = string.Empty;

    /// <summary>JSON object: source id to vintage, as recorded in the manifest.</summary>
    public string? SourceVintages { get; set; }

    public int RowCount { get; set; }

    public DateTime LoadedAt { get; set; }

    public override string ToString() => $"{Dataset} ({RowCount} rows)";
}
