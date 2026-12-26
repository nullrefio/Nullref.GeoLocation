using Nullref.Geolocation.DataBuilder;
using Nullref.Geolocation.DataBuilder.Infrastructure;
using Nullref.Geolocation.DataBuilder.Stages;

// Usage:
//   dotnet run -- build [--phase N] [--offline] [--legacy] [--elevation] [--no-gates]
//   dotnet run -- verify-legacy          (build phase 0 --legacy and diff against the repo's old SeedData CSVs)
//   dotnet run -- notice                 (write NOTICE.md from sources.json)
//
// Environment: GEO_DATA_DIR (default D:\geo), CENSUS_API_KEY, HUD_API_TOKEN.
// Nothing is written to git; all downloads and outputs live under GEO_DATA_DIR.

var command = args.Length > 0 ? args[0] : "build";
var options = new BuildOptions();
for (var i = 1; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--phase": options.Phase = int.Parse(args[++i]); break;
        case "--offline": options.Offline = true; break;
        case "--legacy": options.Legacy = true; break;
        case "--elevation": options.Elevation = true; break;
        case "--no-gates": options.NoGates = true; break;
        default: Console.Error.WriteLine($"Unknown option {args[i]}"); return 2;
    }
}

var paths = GeoPaths.Resolve();
var sources = SourceCatalog.Load();
Console.WriteLine($"Data folder: {paths.Root}");

if (command == "notice")
{
    File.WriteAllText(Path.Combine(paths.Seed, "NOTICE.md"), OutputWriter.BuildNotice(sources));
    return 0;
}

if (command == "verify-legacy")
{
    options.Phase = 0;
    options.Legacy = true;
}
else if (command != "build")
{
    Console.Error.WriteLine("Commands: build | verify-legacy | notice");
    return 2;
}

var ctx = new BuildContext
{
    Options = options,
    Paths = paths,
    Sources = sources,
    Downloader = new Downloader(paths, options.Offline),
};

foreach (var stage in StageList.All().Where(s => s.Phase <= options.Phase))
{
    Console.WriteLine($"== {stage.Name}");
    await stage.RunAsync(ctx);
}

Console.WriteLine("== validation gates");
Validation.Run(ctx);

if (ctx.GateFailures.Count > 0 && options.NoGates)
    Console.Error.WriteLine($"{ctx.GateFailures.Count} validation gate(s) failed; continuing because of --no-gates.");
else if (ctx.GateFailures.Count > 0)
{
    Console.Error.WriteLine($"{ctx.GateFailures.Count} validation gate(s) failed; seed files NOT written.");
    return 1;
}

Console.WriteLine("== writing seed files");
var manifest = OutputWriter.Write(ctx);
Console.WriteLine($"Done: {manifest.Datasets.Count} datasets in {paths.Seed}");

if (command == "verify-legacy") return LegacyVerifier.Run(paths);
return 0;
