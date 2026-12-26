using System.Text;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>Writes the built tables to GEO_DATA_DIR\seed plus manifest.json and the generated NOTICE.md.</summary>
public static class OutputWriter
{
    public static Manifest Write(BuildContext ctx)
    {
        var seed = ctx.Paths.Seed;
        var manifest = new Manifest { GeneratedUtc = DateTime.UtcNow, Phase = ctx.Options.Phase };

        // Remove stale dataset files from a previous (e.g. higher phase) build so the manifest is the full truth.
        foreach (var old in Directory.GetFiles(seed, "*.csv*")) File.Delete(old);

        foreach (var table in ctx.Tables.Values.OrderBy(t => t.LoadOrder))
        {
            var cols = table.Columns.Where(c => c.Phase <= ctx.Options.Phase).ToList();
            if (cols.Count == 0 || table.Rows.Count == 0) continue;

            var ext = table.Rows.Count > 5000 ? ".csv.gz" : ".csv";
            var file = table.Name + ext;
            var path = Path.Combine(seed, file);

            IEnumerable<Row>? rows = null;
            if (table.Name is not ("zip" or "city"))
                rows = table.Rows.OrderBy(r => string.Join("\u0001", table.Key.Select(k => r.S(k) ?? "")), StringComparer.Ordinal);

            var n = table.WriteCsv(path, ctx.Options.Phase, rows);
            manifest.Datasets.Add(new ManifestDataset
            {
                Name = table.Name,
                Table = table.DbTable,
                Key = table.Key,
                File = file,
                Rows = n,
                Sha256 = Downloader.Sha256Of(path),
                Sources = new Dictionary<string, string>(table.SourceVintages),
                Order = table.LoadOrder,
            });
            ctx.Log($"  wrote {file}: {n} rows");
        }

        manifest.Save(seed);
        File.WriteAllText(Path.Combine(seed, "NOTICE.md"), BuildNotice(ctx.Sources));
        return manifest;
    }

    public static string BuildNotice(SourceCatalog sources)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Data sources");
        sb.AppendLine();
        sb.AppendLine("Generated from `sources.json` by Nullref.Geolocation.DataBuilder. Do not edit by hand.");
        sb.AppendLine();
        sb.AppendLine("## Required attributions");
        sb.AppendLine();
        foreach (var a in sources.All.Where(s => !string.IsNullOrWhiteSpace(s.Attribution)).Select(s => s.Attribution).Distinct())
            sb.AppendLine($"- {a}");
        sb.AppendLine("- Map tiles and data: (c) OpenStreetMap contributors, https://www.openstreetmap.org/copyright");
        sb.AppendLine();
        sb.AppendLine("## Sources");
        sb.AppendLine();
        sb.AppendLine("| Id | Source | Vintage | License | URL |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (var s in sources.All)
            sb.AppendLine($"| {s.Id} | {s.Name} | {s.Vintage} | {s.License} | {s.Url} |");
        return sb.ToString();
    }
}
