namespace Nullref.Geolocation.DataStorage.Configuration;

internal class CountyConfiguration : IEntityTypeConfiguration<County>
{
    public void Configure(EntityTypeBuilder<County> builder)
    {
        builder.HasKey(e => e.CountyId);

        builder.HasIndex(e => e.Fips).IsUnique();
        builder.HasIndex(e => e.State);
        builder.HasIndex(e => e.CbsaCode);
    }
}
