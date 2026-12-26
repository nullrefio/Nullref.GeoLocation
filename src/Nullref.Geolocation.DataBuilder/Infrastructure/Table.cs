using System.Globalization;
using System.Text;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>One output row; values are string, int, long, double, bool, string[] or null.</summary>
public sealed class Row
{
    private readonly Dictionary<string, object?> _v = new(StringComparer.Ordinal);

    public object? this[string column]
    {
        get => _v.TryGetValue(column, out var v) ? v : null;
        set => _v[column] = value;
    }

    public string? S(string column) => this[column] switch
    {
        null => null,
        string s => s,
        var o => Table.Format(o),
    };

    public int? I(string column) => this[column] switch
    {
        null => null,
        int i => i,
        long l => checked((int)l),
        double d => (int)Math.Round(d),
        string s when int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) => i,
        _ => null,
    };

    public double? D(string column) => this[column] switch
    {
        null => null,
        double d => d,
        int i => i,
        long l => l,
        string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) => d,
        _ => null,
    };

    public bool? B(string column) => this[column] as bool?;
}

public sealed record Column(string Name, int Phase);

/// <summary>
/// An output dataset: ordered, phase-tagged columns (CSV header = database column names), natural key,
/// and rows. Columns whose phase is above the build phase are not written.
/// </summary>
public sealed class Table
{
    public string Name { get; }
    public string DbTable { get; }
    public string[] Key { get; }
    public int LoadOrder { get; }
    public List<Column> Columns { get; } = [];
    public List<Row> Rows { get; } = [];
    public Dictionary<string, string> SourceVintages { get; } = new();

    public Table(string name, string dbTable, string[] key, int loadOrder, params (string name, int phase)[] columns)
    {
        Name = name;
        DbTable = dbTable;
        Key = key;
        LoadOrder = loadOrder;
        foreach (var (n, p) in columns) Columns.Add(new Column(n, p));
    }

    public Row Add()
    {
        var r = new Row();
        Rows.Add(r);
        return r;
    }

    public Dictionary<string, Row> IndexBy(string column)
    {
        var d = new Dictionary<string, Row>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in Rows)
        {
            var k = r.S(column);
            if (k != null) d.TryAdd(k, r);
        }
        return d;
    }

    public void UsesSource(SourceCatalog catalog, params string[] ids)
    {
        foreach (var id in ids) SourceVintages[id] = catalog[id].Vintage;
    }

    public static string Format(object? v) => v switch
    {
        null => "",
        string s => s,
        bool b => b ? "true" : "false",
        int i => i.ToString(CultureInfo.InvariantCulture),
        long l => l.ToString(CultureInfo.InvariantCulture),
        double d => d.ToString("0.######", CultureInfo.InvariantCulture),
        string[] arr => "{" + string.Join(",", arr.Select(x => "\"" + x.Replace("\"", "\\\"") + "\"")) + "}",
        _ => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "",
    };

    /// <summary>Writes the CSV (gzip if the path ends in .gz) and returns the number of rows written.</summary>
    public int WriteCsv(string path, int phase, IEnumerable<Row>? sorted = null)
    {
        var cols = Columns.Where(c => c.Phase <= phase).ToList();
        Stream s = File.Create(path);
        if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
            s = new System.IO.Compression.GZipStream(s, System.IO.Compression.CompressionLevel.Optimal);
        using var w = new StreamWriter(s, new UTF8Encoding(false)) { NewLine = "\n" };
        w.WriteLine(string.Join(",", cols.Select(c => c.Name)));
        var n = 0;
        foreach (var r in sorted ?? Rows)
        {
            w.WriteLine(string.Join(",", cols.Select(c => Csv.Escape(Format(r[c.Name])))));
            n++;
        }
        return n;
    }
}
