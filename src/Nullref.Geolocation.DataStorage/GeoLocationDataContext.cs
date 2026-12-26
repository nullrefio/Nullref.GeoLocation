namespace Nullref.Geolocation.DataStorage;

/// <summary>
/// EF Core context over the GeoLocation PostgreSQL database (City, State, Zip).
/// </summary>
public class GeoLocationDataContext : DbContext
{
    public const string CollationName = "ci_collation";

    public GeoLocationDataContext(DbContextOptions<GeoLocationDataContext> options) : base(options)
    {
        ChangeTracker.LazyLoadingEnabled = false;
    }

    public DbSet<City> City { get; protected set; } = null!;
    public DbSet<State> State { get; protected set; } = null!;
    public DbSet<Zip> Zip { get; protected set; } = null!;
    public DbSet<DatasetVersion> DatasetVersion { get; protected set; } = null!;
    public DbSet<County> County { get; protected set; } = null!;
    public DbSet<Cbsa> Cbsa { get; protected set; } = null!;
    public DbSet<ZipCounty> ZipCounty { get; protected set; } = null!;
    public DbSet<ZipCongressionalDistrict> ZipCongressionalDistrict { get; protected set; } = null!;
    public DbSet<ZctaBoundary> ZctaBoundary { get; protected set; } = null!;
    public DbSet<ZctaProfile> ZctaProfile { get; protected set; } = null!;
    public DbSet<PlaceProfile> PlaceProfile { get; protected set; } = null!;
    public DbSet<CountyProfile> CountyProfile { get; protected set; } = null!;
    public DbSet<StateProfile> StateProfile { get; protected set; } = null!;
    public DbSet<CountyHazard> CountyHazard { get; protected set; } = null!;

    /// <summary>
    /// Maps to the <c>public.calc_distance</c> SQL function created by the initial migration
    /// (a haversine great-circle distance in miles). Calling this inside a LINQ query lets EF Core
    /// translate the distance calculation to SQL so it runs server-side over every row (e.g. for
    /// nearest-ZIP ordering) instead of materializing the whole table into memory.
    /// </summary>
    public static double CalcDistance(double latitude1, double longitude1, double latitude2, double longitude2)
        => throw new NotSupportedException("This method is a database function stub and can only be used inside an EF Core LINQ query.");

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Matches the naming convention used by the rest of the Nullref Postgres stack:
        // PascalCase .NET members map to snake_case tables/columns.
        optionsBuilder.UseSnakeCaseNamingConvention();
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // PostGIS: ZIP points, ZCTA boundary polygons and point-in-polygon lookups. The generated migration
        // runs CREATE EXTENSION IF NOT EXISTS postgis before any table that uses a geometry column.
        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.HasCollation(CollationName, locale: "en-u-ks-primary", provider: "icu", deterministic: false);
        modelBuilder.UseCollation(CollationName);

        modelBuilder.ApplyConfigurationsFromAssembly(System.Reflection.Assembly.GetExecutingAssembly());

        modelBuilder
            .HasDbFunction(typeof(GeoLocationDataContext).GetMethod(nameof(CalcDistance))!)
            .HasName("calc_distance")
            .HasSchema("public");

        // Every AuditableEntityBase-derived entity gets a concurrency token backed by Postgres'
        // built-in "xmin" system column (the SQL Server rowversion equivalent). This is a shadow
        // property - there is no corresponding TimeStamp/byte[] CLR property to keep in sync.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(AuditableEntityBase).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property<uint>("xmin")
                    .HasColumnName("xmin")
                    .HasColumnType("xid")
                    .ValueGeneratedOnAddOrUpdate()
                    .IsRowVersion();
            }
        }

        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<string>().UseCollation(CollationName);
    }
}
