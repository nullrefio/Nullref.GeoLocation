using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>Phase 3 validation gates (plan section 6: every ZIP has a time zone; district coverage).</summary>
public sealed class Phase3GateStage : IStage
{
    public string Name => "phase 3 gates";
    public int Phase => 3;

    public Task RunAsync(BuildContext ctx)
    {
        var civilian = ctx.Table("zip").Rows.Where(z => !TimeZoneTable.IsMilitary(z.S("state")!)).ToList();
        var noZone = civilian.Count(z => z.S("time_zone") == null);
        ctx.Gate(noZone == 0, $"every non-military ZIP has a time zone ({noZone} without)");

        var withDistrict = civilian.Count(z => z.S("congressional_district") != null);
        var pct = civilian.Count == 0 ? 0 : 100.0 * withDistrict / civilian.Count;
        ctx.Gate(pct >= 97, $">= 97% of non-military ZIPs have a congressional district ({pct:F1}%)");

        // Spot checks: well-known zones.
        string? Zone(string zip) => ctx.Table("zip").Rows.FirstOrDefault(z => z.S("name") == zip)?.S("time_zone");
        ctx.Gate(Zone("30301") == "America/New_York", "spot check: 30301 is America/New_York");
        ctx.Gate(Zone("77001") == "America/Chicago", "spot check: 77001 is America/Chicago");
        ctx.Gate(Zone("85001") == "America/Phoenix", "spot check: 85001 (Phoenix) is America/Phoenix, no DST");
        ctx.Gate(Zone("96801") == "Pacific/Honolulu", "spot check: 96801 is Pacific/Honolulu");
        return Task.CompletedTask;
    }
}
