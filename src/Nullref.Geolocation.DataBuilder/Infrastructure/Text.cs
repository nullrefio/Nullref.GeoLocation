using System.Globalization;
using System.Text;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

public static class Text
{
    /// <summary>Lower-case, accent-stripped form. The database compares names with a case- and accent-insensitive collation.</summary>
    public static string Fold(string s)
    {
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
