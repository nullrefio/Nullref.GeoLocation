using Nullref.Geolocation.DataStorage.Entity;

namespace Nullref.Geolocation.LocationService;

internal class ZipComparer : IEqualityComparer<Zip>
{
    public bool Equals(Zip? x, Zip? y)
    {
        if (x == null && y == null) return true;
        if (x == null || y == null) return false;
        return x.City == y.City && x.State == y.State;
    }

    public int GetHashCode(Zip obj) => (obj.City + "|" + obj.State).GetHashCode();
}
