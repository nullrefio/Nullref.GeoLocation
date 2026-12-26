namespace Nullref.Geolocation.DataStorage.Configuration;

internal class CityConfiguration : IEntityTypeConfiguration<City>
{
    public void Configure(EntityTypeBuilder<City> builder)
    {
        builder.HasKey(e => e.CityId);

        // Natural key (name, state): the seeder upserts by it so CityId stays stable across reloads.
        builder.HasIndex(e => new { e.Name, e.State }).IsUnique();
        builder.HasIndex(e => e.Name);
        builder.HasIndex(e => e.State);
        builder.HasIndex(e => e.CountyFips);
    }
}
