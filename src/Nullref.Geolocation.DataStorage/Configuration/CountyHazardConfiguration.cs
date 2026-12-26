namespace Nullref.Geolocation.DataStorage.Configuration;

internal class CountyHazardConfiguration : IEntityTypeConfiguration<CountyHazard>
{
    public void Configure(EntityTypeBuilder<CountyHazard> builder)
    {
        builder.HasKey(e => e.CountyHazardId);

        builder.HasIndex(e => new { e.CountyFips, e.Hazard }).IsUnique();
    }
}
