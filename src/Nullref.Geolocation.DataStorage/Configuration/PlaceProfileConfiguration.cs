namespace Nullref.Geolocation.DataStorage.Configuration;

internal class PlaceProfileConfiguration : IEntityTypeConfiguration<PlaceProfile>
{
    public void Configure(EntityTypeBuilder<PlaceProfile> builder)
    {
        builder.HasKey(e => e.PlaceProfileId);

        builder.HasIndex(e => e.PlaceGeoid).IsUnique();
    }
}
