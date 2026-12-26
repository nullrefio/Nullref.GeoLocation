namespace Nullref.Geolocation.DataStorage.Configuration;

internal class ZipCongressionalDistrictConfiguration : IEntityTypeConfiguration<ZipCongressionalDistrict>
{
    public void Configure(EntityTypeBuilder<ZipCongressionalDistrict> builder)
    {
        builder.HasKey(e => e.ZipCongressionalDistrictId);

        builder.HasIndex(e => new { e.Zip, e.District, e.Congress }).IsUnique();
        builder.HasIndex(e => e.District);
    }
}
