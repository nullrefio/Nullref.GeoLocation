namespace Nullref.Geolocation.DataStorage.Configuration;

internal class ZctaProfileConfiguration : IEntityTypeConfiguration<ZctaProfile>
{
    public void Configure(EntityTypeBuilder<ZctaProfile> builder)
    {
        builder.HasKey(e => e.ZctaProfileId);

        builder.HasIndex(e => e.Zcta).IsUnique();
    }
}
