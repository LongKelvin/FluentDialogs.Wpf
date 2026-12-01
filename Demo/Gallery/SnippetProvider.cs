using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace FluentDialogs.Demo.Gallery;

/// <summary>
/// Extracts code snippets from the demo's own source files, which are embedded as resources.
/// A snippet is the text between <c>// &lt;sample id="..."&gt;</c> and <c>// &lt;/sample&gt;</c>,
/// so the code the gallery shows is exactly the code that runs.
/// </summary>
public static partial class SnippetProvider
{
    private static readonly Lazy<IReadOnlyDictionary<string, Snippet>> Snippets = new(Load);

    /// <summary>A snippet and the file it came from.</summary>
    public sealed record Snippet(string Code, string FileName);

    /// <summary>Returns the snippet with the given id, or a placeholder when it is missing.</summary>
    public static Snippet Get(string id) =>
        Snippets.Value.TryGetValue(id, out var snippet)
            ? snippet
            : new Snippet($"// Snippet \"{id}\" was not found.", "?");

    [GeneratedRegex("""^\s*//\s*<sample id="(?<id>[^"]+)">\s*$""")]
    private static partial Regex StartMarker();

    [GeneratedRegex("""^\s*//\s*</sample>\s*$""")]
    private static partial Regex EndMarker();

    private static IReadOnlyDictionary<string, Snippet> Load()
    {
        var result = new Dictionary<string, Snippet>(StringComparer.Ordinal);
        var assembly = Assembly.GetExecutingAssembly();

        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("Source/", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name);
            if (stream is null) continue;
            using var reader = new StreamReader(stream);
            var lines = reader.ReadToEnd().Replace("\r\n", "\n").Split('\n');
            var fileName = name["Source/".Length..];

            string? id = null;
            var buffer = new List<string>();
            foreach (var line in lines)
            {
                if (id is null)
                {
                    var start = StartMarker().Match(line);
                    if (start.Success)
                    {
                        id = start.Groups["id"].Value;
                        buffer.Clear();
                    }

                    continue;
                }

                if (EndMarker().IsMatch(line))
                {
                    result[id] = new Snippet(Dedent(buffer), fileName);
                    id = null;
                    continue;
                }

                buffer.Add(line);
            }
        }

        return result;
    }

    private static string Dedent(List<string> lines)
    {
        // Trim blank lines at both ends.
        var first = lines.FindIndex(l => !string.IsNullOrWhiteSpace(l));
        var last = lines.FindLastIndex(l => !string.IsNullOrWhiteSpace(l));
        if (first < 0) return string.Empty;

        var body = lines.GetRange(first, last - first + 1);
        var indent = body.Where(l => !string.IsNullOrWhiteSpace(l))
                         .Min(l => l.Length - l.TrimStart(' ').Length);

        var sb = new StringBuilder();
        foreach (var line in body)
        {
            sb.Append(line.Length >= indent ? line[indent..] : line.TrimStart()).Append('\n');
        }

        return sb.ToString().TrimEnd('\n');
    }
}
