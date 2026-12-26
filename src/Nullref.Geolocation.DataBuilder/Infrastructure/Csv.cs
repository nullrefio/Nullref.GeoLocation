using System.Text;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>Small CSV/TSV reader and writer (RFC 4180 quoting, any single-char delimiter).</summary>
public static class Csv
{
    public static IEnumerable<string[]> Read(TextReader reader, char delimiter = ',')
    {
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (line.Length == 0) continue;
            // Quoted fields may contain line breaks: keep reading until quotes balance.
            while (QuoteCount(line) % 2 == 1)
            {
                var next = reader.ReadLine();
                if (next == null) break;
                line += "\n" + next;
            }
            yield return ParseLine(line, delimiter);
        }
    }

    public static IEnumerable<string[]> ReadFile(string path, char delimiter = ',', Encoding? encoding = null)
    {
        using var reader = OpenText(path, encoding);
        foreach (var row in Read(reader, delimiter)) yield return row;
    }

    /// <summary>Reads rows as dictionaries keyed by the (trimmed) header names.</summary>
    public static IEnumerable<Dictionary<string, string>> ReadDicts(TextReader reader, char delimiter = ',')
    {
        string[]? header = null;
        foreach (var row in Read(reader, delimiter))
        {
            if (header == null)
            {
                header = row.Select(h => h.Trim().TrimStart('\uFEFF')).ToArray();
                continue;
            }
            var d = new Dictionary<string, string>(header.Length, StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < header.Length && i < row.Length; i++) d[header[i]] = row[i];
            yield return d;
        }
    }

    public static IEnumerable<Dictionary<string, string>> ReadDictsFile(string path, char delimiter = ',', Encoding? encoding = null)
    {
        using var reader = OpenText(path, encoding);
        foreach (var row in ReadDicts(reader, delimiter)) yield return row;
    }

    /// <summary>Census population-estimate CSVs are Latin-1, not UTF-8.</summary>
    public static readonly Encoding Latin1 = Encoding.Latin1;

    public static StreamReader OpenText(string path, Encoding? encoding = null)
    {
        Stream s = File.OpenRead(path);
        if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
            s = new System.IO.Compression.GZipStream(s, System.IO.Compression.CompressionMode.Decompress);
        return encoding != null ? new StreamReader(s, encoding) : new StreamReader(s, new UTF8Encoding(false), true);
    }

    public static string Escape(string? v)
    {
        if (string.IsNullOrEmpty(v)) return string.Empty;
        return v.AsSpan().IndexOfAny(['"', ',', '\n', '\r']) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }

    private static int QuoteCount(string s)
    {
        var n = 0;
        foreach (var c in s) if (c == '"') n++;
        return n;
    }

    private static string[] ParseLine(string line, char delimiter)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == delimiter) { fields.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        fields.Add(sb.ToString());
        return fields.ToArray();
    }
}
