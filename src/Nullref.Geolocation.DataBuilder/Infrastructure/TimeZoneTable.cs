namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>
/// Maps a BTS time-zone polygon name plus the ZIP's state to an IANA zone, with standard UTC offset and whether
/// the zone observes daylight saving time. The state matters because several states are split across zones or have
/// their own IANA zone (Indiana, Kentucky, Michigan, North Dakota, Idaho/Oregon, Arizona, Alaska/Aleutians).
/// </summary>
public static class TimeZoneTable
{
    public sealed record Zone(string Iana, int OffsetMinutes, bool ObservesDst);

    private static readonly Dictionary<string, Zone> Zones = new[]
    {
        new Zone("America/New_York", -300, true), new Zone("America/Detroit", -300, true),
        new Zone("America/Indiana/Indianapolis", -300, true), new Zone("America/Kentucky/Louisville", -300, true),
        new Zone("America/Chicago", -360, true), new Zone("America/Indiana/Knox", -360, true),
        new Zone("America/Menominee", -360, true), new Zone("America/North_Dakota/Center", -360, true),
        new Zone("America/Denver", -420, true), new Zone("America/Boise", -420, true),
        new Zone("America/Phoenix", -420, false),
        new Zone("America/Los_Angeles", -480, true),
        new Zone("America/Anchorage", -540, true), new Zone("America/Adak", -600, true),
        new Zone("Pacific/Honolulu", -600, false),
        new Zone("America/Puerto_Rico", -240, false),
        new Zone("Pacific/Pago_Pago", -660, false),
        new Zone("Pacific/Guam", 600, false), new Zone("Pacific/Majuro", 720, false),
        new Zone("Pacific/Pohnpei", 660, false), new Zone("Pacific/Palau", 540, false),
    }.ToDictionary(z => z.Iana);

    private static readonly Dictionary<string, string> StateDefaults = new()
    {
        ["AL"] = "America/Chicago", ["AK"] = "America/Anchorage", ["AZ"] = "America/Phoenix", ["AR"] = "America/Chicago",
        ["CA"] = "America/Los_Angeles", ["CO"] = "America/Denver", ["CT"] = "America/New_York", ["DE"] = "America/New_York",
        ["DC"] = "America/New_York", ["FL"] = "America/New_York", ["GA"] = "America/New_York", ["HI"] = "Pacific/Honolulu",
        ["ID"] = "America/Boise", ["IL"] = "America/Chicago", ["IN"] = "America/Indiana/Indianapolis", ["IA"] = "America/Chicago",
        ["KS"] = "America/Chicago", ["KY"] = "America/Kentucky/Louisville", ["LA"] = "America/Chicago", ["ME"] = "America/New_York",
        ["MD"] = "America/New_York", ["MA"] = "America/New_York", ["MI"] = "America/Detroit", ["MN"] = "America/Chicago",
        ["MS"] = "America/Chicago", ["MO"] = "America/Chicago", ["MT"] = "America/Denver", ["NE"] = "America/Chicago",
        ["NV"] = "America/Los_Angeles", ["NH"] = "America/New_York", ["NJ"] = "America/New_York", ["NM"] = "America/Denver",
        ["NY"] = "America/New_York", ["NC"] = "America/New_York", ["ND"] = "America/Chicago", ["OH"] = "America/New_York",
        ["OK"] = "America/Chicago", ["OR"] = "America/Los_Angeles", ["PA"] = "America/New_York", ["RI"] = "America/New_York",
        ["SC"] = "America/New_York", ["SD"] = "America/Chicago", ["TN"] = "America/Chicago", ["TX"] = "America/Chicago",
        ["UT"] = "America/Denver", ["VT"] = "America/New_York", ["VA"] = "America/New_York", ["WA"] = "America/Los_Angeles",
        ["WV"] = "America/New_York", ["WI"] = "America/Chicago", ["WY"] = "America/Denver",
        ["PR"] = "America/Puerto_Rico", ["VI"] = "America/Puerto_Rico", ["AS"] = "Pacific/Pago_Pago", ["GU"] = "Pacific/Guam",
        ["MP"] = "Pacific/Guam", ["MH"] = "Pacific/Majuro", ["FM"] = "Pacific/Pohnpei", ["PW"] = "Pacific/Palau",
    };

    /// <summary>Military mail (APO/FPO/DPO) has no time zone.</summary>
    public static bool IsMilitary(string state) => state is "AA" or "AE" or "AP";

    public static Zone? Get(string? iana) => iana != null && Zones.TryGetValue(iana, out var z) ? z : null;

    public static string? StateDefault(string state) => StateDefaults.GetValueOrDefault(state);

    /// <summary>The zone family named by a BTS polygon's attribute text ("Eastern", "Central", "E", ...), or null.</summary>
    public static string? Family(IEnumerable<string> attributeValues)
    {
        foreach (var raw in attributeValues)
        {
            var v = raw.Trim().ToLowerInvariant();
            if (v.Length == 0) continue;
            if (v.Contains("eastern")) return "eastern";
            if (v.Contains("central")) return "central";
            if (v.Contains("mountain")) return "mountain";
            if (v.Contains("pacific")) return "pacific";
            if (v.Contains("alaska")) return "alaska";
            if (v.Contains("hawaii") || v.Contains("aleutian")) return "hawaii";
            if (v.Contains("atlantic")) return "atlantic";
            if (v.Contains("samoa")) return "samoa";
            if (v.Contains("chamorro") || v.Contains("guam")) return "chamorro";
        }
        foreach (var raw in attributeValues)
            switch (raw.Trim().ToUpperInvariant())
            {
                case "E": case "EST": case "EDT": return "eastern";
                case "C": case "CST": case "CDT": return "central";
                case "M": case "MST": case "MDT": return "mountain";
                case "P": case "PST": case "PDT": return "pacific";
            }
        return null;
    }

    /// <summary>IANA zone for a family within a state; <paramref name="countyFips"/> separates the Navajo Nation (Apache County) from the rest of Arizona.</summary>
    public static string? Iana(string family, string state, string? countyFips) => family switch
    {
        "eastern" => state switch
        {
            "IN" => "America/Indiana/Indianapolis",
            "KY" => "America/Kentucky/Louisville",
            "MI" => "America/Detroit",
            _ => "America/New_York",
        },
        "central" => state switch
        {
            "IN" => "America/Indiana/Knox",
            "MI" => "America/Menominee",
            "ND" => "America/North_Dakota/Center",
            _ => "America/Chicago",
        },
        "mountain" => state switch
        {
            // Arizona does not observe DST, except the Navajo Nation (approximated by Apache County).
            "AZ" => countyFips == "04001" ? "America/Denver" : "America/Phoenix",
            "ID" or "OR" => "America/Boise",
            _ => "America/Denver",
        },
        "pacific" => "America/Los_Angeles",
        "alaska" => "America/Anchorage",
        "hawaii" => state == "AK" ? "America/Adak" : "Pacific/Honolulu",
        "atlantic" => "America/Puerto_Rico",
        "samoa" => "Pacific/Pago_Pago",
        "chamorro" => "Pacific/Guam",
        _ => null,
    };
}
