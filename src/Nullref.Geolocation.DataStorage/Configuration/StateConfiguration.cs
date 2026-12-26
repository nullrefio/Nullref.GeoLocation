namespace Nullref.Geolocation.DataStorage.Configuration;

internal class StateConfiguration : IEntityTypeConfiguration<State>
{
    public void Configure(EntityTypeBuilder<State> builder)
    {
        builder.HasKey(e => e.StateId);

        // Natural key: the seeder upserts by it.
        builder.HasIndex(e => e.Abbr).IsUnique();
        builder.HasIndex(e => e.Name);
    }
}
