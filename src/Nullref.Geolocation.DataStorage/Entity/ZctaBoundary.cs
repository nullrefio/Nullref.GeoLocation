using NetTopologySuite.Geometries;

namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'ZctaBoundary' table: ZCTA polygons (Census cartographic boundary file, 1:500k) loaded by the migrations job
/// at deploy time (not from git), with a pre-simplified copy for map display.
/// </summary>
public class ZctaBoundary : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Zcta = 5;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ZctaBoundaryId { get; internal set; }

    [MaxLength(MaxLengthValues.Zcta)]
    [Required]
    public string Zcta { get; set; } = string.Empty;

    /// <summary>geometry(MultiPolygon, 4326)</summary>
    public MultiPolygon Geom { get; set; } = null!;

    /// <summary>Simplified copy (ST_SimplifyPreserveTopology) for drawing on a map.</summary>
    public MultiPolygon? GeomSimplified { get; set; }
}
