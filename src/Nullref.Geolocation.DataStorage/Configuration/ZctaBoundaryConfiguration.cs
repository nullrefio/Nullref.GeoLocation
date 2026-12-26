namespace Nullref.Geolocation.DataStorage.Configuration;

internal class ZctaBoundaryConfiguration : IEntityTypeConfiguration<ZctaBoundary>
{
    public void Configure(EntityTypeBuilder<ZctaBoundary> builder)
    {
        builder.HasKey(e => e.ZctaBoundaryId);

        builder.HasIndex(e => e.Zcta).IsUnique();

        builder.Property(e => e.Geom).HasColumnType("geometry (MultiPolygon, 4326)");
        builder.Property(e => e.GeomSimplified).HasColumnType("geometry (MultiPolygon, 4326)");
        builder.HasIndex(e => e.Geom).HasMethod("gist");
    }
}
