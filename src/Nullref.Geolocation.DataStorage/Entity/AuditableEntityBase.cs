namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// Base entity that carries the audit columns present on every GeoLocation table
/// (CreatedBy, CreatedDate, ModifiedBy, ModifiedDate).
/// <para>
/// Concurrency is handled separately: <see cref="GeoLocationDataContext"/> maps a shadow "xmin"
/// property (Postgres' built-in system column) as the row-version concurrency token for every
/// entity derived from this base, so there is no CLR-visible TimeStamp/byte[] property here.
/// </para>
/// </summary>
public abstract class AuditableEntityBase
{
    public readonly struct AuditMaxLengthValues
    {
        public const int CreatedBy = 100;
        public const int ModifiedBy = 100;
    }

    [MaxLength(AuditMaxLengthValues.CreatedBy)]
    public string? CreatedBy { get; internal set; }

    public DateTime? CreatedDate { get; internal set; }

    [MaxLength(AuditMaxLengthValues.ModifiedBy)]
    public string? ModifiedBy { get; internal set; }

    public DateTime? ModifiedDate { get; internal set; }
}
