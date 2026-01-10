using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ClipForge.Core;

public static class BulkImporter
{
    private static readonly Regex UrlRegex = new("https?://[^\\s\"<>)(]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static List<string> FromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new List<string>();
        }

        return UrlRegex.Matches(text)
            .Select(m => m.Value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static async Task<List<string>> FromFileAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return new List<string>();
        }

        var content = await File.ReadAllTextAsync(path);
        return FromText(content);
    }
}
