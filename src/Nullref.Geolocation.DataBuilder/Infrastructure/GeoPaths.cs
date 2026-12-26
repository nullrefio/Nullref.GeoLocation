namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>
/// Where all downloaded and generated data lives. None of it is stored in git.
/// Root is <c>GEO_DATA_DIR</c> if set, else <c>D:\geo</c> on Windows (<c>~/geo</c> elsewhere).
/// <list type="bullet">
/// <item><c>cache</c>: raw downloads (reruns are offline)</item>
/// <item><c>seed</c>: built CSVs + manifest.json, consumed by the Migrations project</item>
/// <item><c>boundaries</c>: downloaded polygon files</item>
/// </list>
/// </summary>
public sealed class GeoPaths
{
    public string Root { get; }
    public string Cache => Path.Combine(Root, "cache");
    public string Seed => Path.Combine(Root, "seed");
    public string Boundaries => Path.Combine(Root, "boundaries");

    private GeoPaths(string root) => Root = root;

    public static GeoPaths Resolve()
    {
        var root = Environment.GetEnvironmentVariable("GEO_DATA_DIR");
        if (string.IsNullOrWhiteSpace(root))
        {
            root = OperatingSystem.IsWindows()
                ? @"D:\geo"
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "geo");
        }
        var paths = new GeoPaths(root);
        Directory.CreateDirectory(paths.Cache);
        Directory.CreateDirectory(paths.Seed);
        Directory.CreateDirectory(paths.Boundaries);
        return paths;
    }
}
