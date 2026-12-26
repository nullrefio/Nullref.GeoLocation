namespace Nullref.Geolocation.DataStorage.Configuration;

internal class CbsaConfiguration : IEntityTypeConfiguration<Cbsa>
{
    public void Configure(EntityTypeBuilder<Cbsa> builder)
    {
        builder.HasKey(e => e.CbsaId);

        builder.HasIndex(e => e.Code).IsUnique();
    }
}
