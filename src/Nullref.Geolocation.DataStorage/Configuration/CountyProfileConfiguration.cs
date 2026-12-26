namespace Nullref.Geolocation.DataStorage.Configuration;

internal class CountyProfileConfiguration : IEntityTypeConfiguration<CountyProfile>
{
    public void Configure(EntityTypeBuilder<CountyProfile> builder)
    {
        builder.HasKey(e => e.CountyProfileId);

        builder.HasIndex(e => e.CountyFips).IsUnique();
    }
}
