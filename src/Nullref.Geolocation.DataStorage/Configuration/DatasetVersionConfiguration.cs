namespace Nullref.Geolocation.DataStorage.Configuration;

internal class DatasetVersionConfiguration : IEntityTypeConfiguration<DatasetVersion>
{
    public void Configure(EntityTypeBuilder<DatasetVersion> builder)
    {
        builder.HasKey(e => e.DatasetVersionId);

        builder.HasIndex(e => e.Dataset).IsUnique();
    }
}
