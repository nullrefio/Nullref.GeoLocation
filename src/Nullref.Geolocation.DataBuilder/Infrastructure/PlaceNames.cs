using System.Text.RegularExpressions;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>
/// Normalizes postal city names and Census place names so they can be matched:
/// strips the legal suffix Census appends ("Houston city" to "houston"), folds St./Saint, Ft./Fort, Mt./Mount,
/// accents, punctuation and "Twp" vs "Township".
/// </summary>
public static partial class PlaceNames
{
    [GeneratedRegex(@"\s*\((balance|pt\.?)\)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex BalanceSuffix();

    [GeneratedRegex(@"\s+(city and borough|city and county|consolidated government|metropolitan government|unified government|urban county|metro government|municipality|charter township|township|twp|town|village|borough|city|cdp|plantation|comunidad|zona urbana|county)$", RegexOptions.IgnoreCase)]
    private static partial Regex LegalSuffix();

    [GeneratedRegex(@"[^a-z0-9 ]")]
    private static partial Regex Punct();

    /// <summary>The legal/place type word from a Census name ("Houston city" gives "city").</summary>
    public static string PlaceType(string censusName, string fallback = "place")
    {
        var m = LegalSuffix().Match(BalanceSuffix().Replace(censusName, ""));
        return m.Success ? m.Value.Trim().ToLowerInvariant() switch { "cdp" => "CDP", var t => t } : fallback;
    }

    /// <summary>All keys a place can be matched under (full name, and the first name of consolidated "A-B" governments).</summary>
    public static IEnumerable<string> Keys(string censusName)
    {
        var hadBalance = BalanceSuffix().IsMatch(censusName);
        var s = BalanceSuffix().Replace(censusName, "");
        var consolidated = hadBalance || Regex.IsMatch(s, @"(metropolitan|consolidated|unified|metro) government|city and borough|urban county|-[^-]*\scounty$", RegexOptions.IgnoreCase);
        // Census appends exactly ONE legal suffix ("Salt Lake City city"), so strip once; also keep the unstripped
        // form for names that carry none ("Carson City").
        var stripped = LegalSuffix().Replace(s, "");
        yield return Normalize(stripped);
        if (stripped != s) yield return Normalize(s);
        // "O'Fallon" is "O Fallon" in postal data; "Coeur d'Alene" is "Coeur D Alene".
        if (stripped.Contains('\'')) yield return Normalize(stripped.Replace("'", " "));
        if (stripped.StartsWith("Urban ", StringComparison.OrdinalIgnoreCase))
            yield return Normalize(stripped[6..]);
        if (consolidated)
        {
            var first = stripped.Split('/', '-')[0];
            if (first != stripped) yield return Normalize(first);
        }
    }

    /// <summary>Key for a postal city name.</summary>
    public static string PostalKey(string postalCity) => Normalize(postalCity);

    public static string Normalize(string s)
    {
        s = Text.Fold(s).Replace("&", " and ").Replace("'", "");
        s = Punct().Replace(s, " ");
        var tokens = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => t switch
        {
            "st" => "saint",
            "ste" => "sainte",
            "ft" => "fort",
            "mt" => "mount",
            "twp" => "township",
            _ => t,
        });
        return string.Join(' ', tokens);
    }

    /// <summary>Title-cases an all-caps USPS city name ("O'FALLON" gives "O'Fallon", "MCKINNEY" gives "McKinney").</summary>
    public static string TitleCaseCity(string upper)
    {
        var small = new HashSet<string> { "of", "the", "and", "on", "in", "de", "la", "del" };
        var words = upper.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var w = 0; w < words.Length; w++)
        {
            if (w > 0 && small.Contains(words[w])) continue;
            var chars = words[w].ToCharArray();
            var cap = true;
            for (var i = 0; i < chars.Length; i++)
            {
                if (cap && char.IsLetter(chars[i])) { chars[i] = char.ToUpperInvariant(chars[i]); cap = false; }
                if (chars[i] is '-' or '/' or '.') cap = true;
                if (chars[i] == '\'' && i == 1) cap = true; // O'Fallon, D'Iberville
            }
            var word = new string(chars);
            if (word.Length > 3 && word.StartsWith("Mc", StringComparison.Ordinal)) word = "Mc" + char.ToUpperInvariant(word[2]) + word[3..];
            words[w] = word;
        }
        return string.Join(' ', words);
    }
}
