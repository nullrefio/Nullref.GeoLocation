namespace Nullref.Geolocation.DataStorage.Configuration;

internal class ZipConfiguration : IEntityTypeConfiguration<Zip>
{
    public void Configure(EntityTypeBuilder<Zip> builder)
    {
        builder.HasKey(e => e.ZipId);

        builder.HasIndex(e => e.City);
        // Natural key: the seeder upserts by it so ZipId (exposed as ZipInfo.Id) stays stable across reloads.
        builder.HasIndex(e => e.Name).IsUnique();
        builder.HasIndex(e => e.State);
        builder.HasIndex(e => e.Population);
        builder.HasIndex(e => e.Zcta);
        builder.HasIndex(e => e.ParentZcta);
        builder.HasIndex(e => e.CountyFips);
        builder.HasIndex(e => e.CbsaCode);

        builder.Property(e => e.Geom).HasColumnType("geometry (Point, 4326)");
        builder.HasIndex(e => e.Geom).HasMethod("gist");
    }
}
