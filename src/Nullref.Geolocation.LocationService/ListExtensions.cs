namespace Nullref.Geolocation.LocationService;

internal static class ListExtensions
{
    /// <summary>Runs an action on a list and returns the same list, so it can end a LINQ chain.</summary>
    public static List<T> Also<T>(this List<T> list, Action<List<T>> action)
    {
        action(list);
        return list;
    }
}
