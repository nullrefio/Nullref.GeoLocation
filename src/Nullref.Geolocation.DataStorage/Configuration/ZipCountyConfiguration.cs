namespace Nullref.Geolocation.DataStorage.Configuration;

internal class ZipCountyConfiguration : IEntityTypeConfiguration<ZipCounty>
{
    public void Configure(EntityTypeBuilder<ZipCounty> builder)
    {
        builder.HasKey(e => e.ZipCountyId);

        builder.HasIndex(e => new { e.Zip, e.CountyFips }).IsUnique();
        builder.HasIndex(e => e.CountyFips);
    }
}
