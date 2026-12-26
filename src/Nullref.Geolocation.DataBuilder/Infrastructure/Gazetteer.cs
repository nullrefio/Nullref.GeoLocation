using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

public sealed record GazRecord(string Geoid, string Name, string Lsad, string AnsiCode, double? LandSqMi, double? WaterSqMi, double? Lat, double? Lon, string State);

/// <summary>Census Gazetteer files: land/water area, internal point, GNIS id (ANSICODE) and legal type (LSAD).</summary>
public static class Gazetteer
{
    public static async Task<List<GazRecord>> LoadAsync(BuildContext ctx, string sourceId)
    {
        var src = ctx.Sources[sourceId];
        var zipPath = await ctx.Downloader.GetFileAsync(src.Url, "gazetteer/" + Path.GetFileName(new Uri(src.Url).AbsolutePath));
        using var archive = ZipFile.OpenRead(zipPath);
        var entry = archive.Entries.First(e => e.Name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase));
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);

        var header = reader.ReadLine() ?? throw new InvalidDataException(src.Url + " is empty");
        // Older files are tab-delimited, the 2026 files are documented as pipe-delimited: detect it.
        var delim = header.Contains('|') ? '|' : header.Contains('\t') ? '\t' : ',';
        var names = header.TrimStart('﻿').Split(delim).Select(h => h.Trim()).ToArray();
        int Idx(string n) => Array.FindIndex(names, x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase));
        int iUsps = Idx("USPS"), iGeoid = Idx("GEOID"), iAnsi = Idx("ANSICODE"), iName = Idx("NAME"), iLsad = Idx("LSAD"),
            iLand = Idx("ALAND_SQMI"), iWater = Idx("AWATER_SQMI"), iLat = Idx("INTPTLAT"), iLon = Idx("INTPTLONG");

        var list = new List<GazRecord>();
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (line.Length == 0) continue;
            var f = line.Split(delim);
            string S(int i) => i >= 0 && i < f.Length ? f[i].Trim() : "";
            double? D(int i) => double.TryParse(S(i), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
            list.Add(new GazRecord(S(iGeoid), S(iName), S(iLsad), S(iAnsi), D(iLand), D(iWater), D(iLat), D(iLon), S(iUsps)));
        }
        return list;
    }
}
