namespace Nullref.Geolocation.DataBuilder.Infrastructure;

public sealed class BuildOptions
{
    public int Phase { get; set; } = Schema.LatestPhase;
    public bool Offline { get; set; }
    /// <summary>Phase 0 only: reproduce the legacy population figures so the output can be compared with the old CSVs.</summary>
    public bool Legacy { get; set; }
    /// <summary>Elevation lookups are slow (~70k calls); only run when asked.</summary>
    public bool Elevation { get; set; }
    /// <summary>Report gate failures but still write the seed files.</summary>
    public bool NoGates { get; set; }
}

/// <summary>Everything a stage needs: paths, sources, downloader, the output tables built so far, and a report.</summary>
public sealed class BuildContext
{
    public required BuildOptions Options { get; init; }
    public required GeoPaths Paths { get; init; }
    public required SourceCatalog Sources { get; init; }
    public required Downloader Downloader { get; init; }

    public Dictionary<string, Table> Tables { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Report { get; } = [];
    public List<string> GateFailures { get; } = [];
    /// <summary>Scratch data shared between stages (e.g. Census place estimates used again by the gates).</summary>
    public Dictionary<string, object> Items { get; } = new();

    public Table Table(string name) => Tables[name];
    public bool Has(string name) => Tables.ContainsKey(name);

    public void Log(string message)
    {
        Console.WriteLine(message);
    }

    public void Note(string message)
    {
        Report.Add(message);
        Console.WriteLine("  note: " + message);
    }

    /// <summary>Records a validation-gate failure; the build fails after all gates have run.</summary>
    public void Gate(bool ok, string message)
    {
        if (ok) { Console.WriteLine("  gate ok:   " + message); return; }
        GateFailures.Add(message);
        Console.WriteLine("  GATE FAIL: " + message);
    }

    public static string RequireEnv(string name, string whereToGetIt)
    {
        var v = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(v))
            throw new InvalidOperationException($"Environment variable {name} is not set. {whereToGetIt}");
        return v.Trim();
    }

    public string CensusKey => RequireEnv("CENSUS_API_KEY", "Free key: https://api.census.gov/data/key_signup.html");
    public string HudToken => RequireEnv("HUD_API_TOKEN", "Free token: register at https://www.huduser.gov/portal/dataset/uspszip-api.html");
}

public interface IStage
{
    string Name { get; }
    /// <summary>The plan phase this stage belongs to; skipped when the build phase is lower.</summary>
    int Phase { get; }
    Task RunAsync(BuildContext ctx);
}
