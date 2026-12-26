using Microsoft.EntityFrameworkCore;
using Nullref.Geolocation.DataStorage;

namespace Nullref.Geolocation.LocationService.Tests;

public abstract class TestBase : IDisposable
{
    private readonly DbContextOptions<GeoLocationDataContext> _options;

    protected TestBase()
    {
        _options = new DbContextOptionsBuilder<GeoLocationDataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    protected GeoLocationDataContext CreateContext() => new(_options);

    protected GeoLocationService CreateSut() => new(new Factory(_options));

    protected void Seed(Action<GeoLocationDataContext> seed)
    {
        using var context = CreateContext();
        seed(context);
        context.SaveChanges();
    }

    public void Dispose() => GC.SuppressFinalize(this);

    private sealed class Factory(DbContextOptions<GeoLocationDataContext> options) : IDbContextFactory<GeoLocationDataContext>
    {
        public GeoLocationDataContext CreateDbContext() => new(options);
    }
}
