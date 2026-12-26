using System.Globalization;
using System.Text.Json;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>Census Data API (ACS 5-year, 2020 Decennial). One call per geography level; raw JSON is cached.</summary>
public sealed class CensusApi(BuildContext ctx)
{
    /// <summary>
    /// Returns the rows (without the header) as dictionaries keyed by column name.
    /// <paramref name="forClause"/> e.g. "zip code tabulation area:*"; <paramref name="inClause"/> e.g. "state:*".
    /// </summary>
    public async Task<List<Dictionary<string, string?>>> QueryAsync(string sourceId, string get, string forClause, string? inClause, string cacheName)
    {
        var src = ctx.Sources[sourceId];
        var url = $"{src.Url}?get={get}&for={forClause.Replace(" ", "%20")}";
        if (inClause != null) url += $"&in={inClause.Replace(" ", "%20")}";
        url += "&key=" + ctx.CensusKey;

        // The cache name carries no secret; the key is only in the request URL.
        var path = await ctx.Downloader.GetFileAsync(url, "census/" + cacheName);
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        var rows = doc.RootElement.EnumerateArray().ToList();
        var header = rows[0].EnumerateArray().Select(e => e.GetString() ?? "").ToArray();
        var result = new List<Dictionary<string, string?>>(rows.Count - 1);
        foreach (var r in rows.Skip(1))
        {
            var d = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            var i = 0;
            foreach (var cell in r.EnumerateArray())
                d[header[i++]] = cell.ValueKind == JsonValueKind.Null ? null : cell.ToString();
            result.Add(d);
        }
        return result;
    }

    /// <summary>ACS returns negative sentinels (e.g. -666666666) for "not available"; those become null.</summary>
    public static int? Estimate(string? raw)
    {
        if (raw == null) return null;
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return null;
        return d < 0 ? null : (int)Math.Round(d);
    }

    public static double? Decimal(string? raw)
    {
        if (raw == null) return null;
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return null;
        return d < 0 ? null : d;
    }

    /// <summary>Last year of a vintage such as "2020-2024".</summary>
    public static int EndYear(string vintage) => int.Parse(vintage[^4..], CultureInfo.InvariantCulture);
}
