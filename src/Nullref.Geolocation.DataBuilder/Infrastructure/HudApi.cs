using System.Text.Json;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

public sealed record HudRow(string Zip, string? CountyOrOther, string? City, string? State, double Res, double Bus, double Oth, double Tot);

/// <summary>
/// HUD-USPS ZIP crosswalk API. Types: 1 zip-tract, 2 zip-county, 3 zip-cbsa, 5 zip-cd, 11 zip-countysub. Each row also
/// carries the USPS preferred city and state of the ZIP. Needs HUD_API_TOKEN. Raw JSON is cached.
/// </summary>
public sealed class HudApi(BuildContext ctx)
{
    public async Task<List<HudRow>> GetAsync(int type)
    {
        var url = $"{ctx.Sources["hud-usps"].Url}?type={type}&query=All";
        var path = await ctx.Downloader.GetFileAsync(url, $"hud/usps-type{type}.json", ctx.HudToken);
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));

        var root = doc.RootElement;
        if (root.TryGetProperty("data", out var data)) root = data;
        if (!root.TryGetProperty("results", out var results))
            throw new InvalidDataException($"HUD response for type {type} has no data.results (is the token valid?).");

        // The second column is named after the crosswalk: county, tract, cbsa, cd, countysub.
        string? SecondKey(JsonElement e) =>
            e.EnumerateObject().Select(p => p.Name).FirstOrDefault(n => n is "county" or "tract" or "cbsa" or "cd" or "countysub" or "geoid");

        var list = new List<HudRow>();
        foreach (var e in results.EnumerateArray())
        {
            string? Str(string n) => e.TryGetProperty(n, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : null;
            double Num(string n) => e.TryGetProperty(n, out var v) && v.ValueKind != JsonValueKind.Null &&
                                    double.TryParse(v.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0;
            var zip = Str("zip");
            if (zip == null) continue;
            var key = SecondKey(e);
            list.Add(new HudRow(zip.PadLeft(5, '0'), key == null ? null : Str(key), Str("city"), Str("state"),
                Num("res_ratio"), Num("bus_ratio"), Num("oth_ratio"), Num("tot_ratio")));
        }
        return list;
    }
}
