namespace Nullref.Geolocation.DataStorage.Configuration;

internal class StateProfileConfiguration : IEntityTypeConfiguration<StateProfile>
{
    public void Configure(EntityTypeBuilder<StateProfile> builder)
    {
        builder.HasKey(e => e.StateProfileId);

        builder.HasIndex(e => e.StateAbbr).IsUnique();
    }
}
