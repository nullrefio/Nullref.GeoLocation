using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder;

/// <summary>Phase 0 proof: diff a phase-0 --legacy build against the CSVs the project was originally seeded with.</summary>
public static class LegacyVerifier
{
    public static int Run(GeoPaths paths)
    {
        var dir = FindLegacyDir();
        if (dir == null)
        {
            Console.WriteLine("Could not find src/Nullref.Geolocation.DataStorage.Migrations/SeedData from here; skipping the diff.");
            return 0;
        }

        var bad = 0;
        foreach (var name in new[] { "states", "cities", "zips" })
        {
            var built = name switch { "states" => "state", "cities" => "city", _ => "zip" };
            var builtPath = Directory.GetFiles(paths.Seed, built + ".csv*").FirstOrDefault();
            if (builtPath == null) { Console.WriteLine($"{name}: no built file"); bad++; continue; }

            var expected = File.ReadAllLines(Path.Combine(dir, name + ".csv"));
            using var r = Csv.OpenText(builtPath);
            var actual = new List<string>();
            string? l;
            while ((l = r.ReadLine()) != null) actual.Add(l);
            // Compare on the legacy columns only (the built file may carry extra newer columns).
            var width = expected[0].Split(',').Length;
            var actualTrim = actual.Select(x => string.Join(",", Csv.Read(new StringReader(x)).First().Take(width).Select(Csv.Escape))).ToList();

            var set = new HashSet<string>(expected);
            var diff = actualTrim.Count(x => !set.Contains(x));
            var identical = expected.Length == actualTrim.Count && expected.SequenceEqual(actualTrim);
            Console.WriteLine($"{name}: expected {expected.Length} lines, built {actualTrim.Count}, lines not in legacy file: {diff}, byte-identical: {identical}");
            if (!identical) bad++;
        }
        return bad == 0 ? 0 : 3;
    }

    private static string? FindLegacyDir()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null)
        {
            var p = Path.Combine(d.FullName, "Nullref.Geolocation.DataStorage.Migrations", "SeedData");
            if (Directory.Exists(p)) return p;
            d = d.Parent;
        }
        return null;
    }
}
