using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace FluentDialogs.Demo.Gallery;

/// <summary>Languages the code viewer can highlight.</summary>
public enum CodeLanguage
{
    CSharp,
    Xaml
}

/// <summary>
/// Attached properties that fill a <see cref="TextBlock"/> with syntax-highlighted code.
/// Colors follow Visual Studio's light and dark palettes and update when the theme changes.
/// </summary>
public static partial class CodeHighlighter
{
    public static readonly DependencyProperty CodeProperty = DependencyProperty.RegisterAttached(
        "Code", typeof(string), typeof(CodeHighlighter), new PropertyMetadata(null, OnChanged));

    public static readonly DependencyProperty LanguageProperty = DependencyProperty.RegisterAttached(
        "Language", typeof(CodeLanguage), typeof(CodeHighlighter), new PropertyMetadata(CodeLanguage.CSharp, OnChanged));

    public static string? GetCode(DependencyObject d) => (string?)d.GetValue(CodeProperty);
    public static void SetCode(DependencyObject d, string? value) => d.SetValue(CodeProperty, value);
    public static CodeLanguage GetLanguage(DependencyObject d) => (CodeLanguage)d.GetValue(LanguageProperty);
    public static void SetLanguage(DependencyObject d, CodeLanguage value) => d.SetValue(LanguageProperty, value);

    private static readonly List<WeakReference<TextBlock>> Tracked = [];

    private enum Token { Plain, Comment, String, Keyword, Type, Number, Attribute, Tag, AttrName, AttrValue, Markup, Punct }

    private sealed record Palette(Brush Plain, Brush Comment, Brush String, Brush Keyword, Brush Type, Brush Number,
                                  Brush Attribute, Brush Tag, Brush AttrName, Brush AttrValue, Brush Markup, Brush Punct);

    private static Palette Light { get; } = MakePalette("#1F1F1F", "#008000", "#A31515", "#0000FF", "#267F99", "#098658",
                                                         "#267F99", "#800000", "#E50000", "#0000FF", "#AF00DB", "#800000");

    private static Palette Dark { get; } = MakePalette("#D4D4D4", "#6A9955", "#CE9178", "#569CD6", "#4EC9B0", "#B5CEA8",
                                                        "#4EC9B0", "#569CD6", "#9CDCFE", "#CE9178", "#C586C0", "#808080");

    private static Palette MakePalette(params string[] hex)
    {
        var b = hex.Select(h =>
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(h));
            brush.Freeze();
            return (Brush)brush;
        }).ToArray();
        return new Palette(b[0], b[1], b[2], b[3], b[4], b[5], b[6], b[7], b[8], b[9], b[10], b[11]);
    }

    /// <summary>Re-highlights every code block, e.g. after switching between light and dark.</summary>
    public static void RefreshAll()
    {
        Tracked.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (var weak in Tracked.ToList())
        {
            if (weak.TryGetTarget(out var block))
            {
                Render(block);
            }
        }
    }

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock block) return;

        if (!Tracked.Any(w => w.TryGetTarget(out var t) && ReferenceEquals(t, block)))
        {
            Tracked.Add(new WeakReference<TextBlock>(block));
        }

        Render(block);
    }

    private static bool IsDarkTheme()
    {
        var surface = Application.Current?.TryFindResource("FDSemSurfacePrimary") is Color c ? c : Colors.White;
        return (0.2126 * surface.R + 0.7152 * surface.G + 0.0722 * surface.B) / 255 < 0.5;
    }

    private static void Render(TextBlock block)
    {
        var code = GetCode(block) ?? string.Empty;
        var palette = IsDarkTheme() ? Dark : Light;
        var tokens = GetLanguage(block) == CodeLanguage.Xaml ? TokenizeXaml(code) : TokenizeCSharp(code);

        block.Inlines.Clear();
        foreach (var (text, kind) in tokens)
        {
            block.Inlines.Add(new Run(text) { Foreground = Pick(palette, kind) });
        }
    }

    private static Brush Pick(Palette p, Token t) => t switch
    {
        Token.Comment => p.Comment,
        Token.String => p.String,
        Token.Keyword => p.Keyword,
        Token.Type => p.Type,
        Token.Number => p.Number,
        Token.Attribute => p.Attribute,
        Token.Tag => p.Tag,
        Token.AttrName => p.AttrName,
        Token.AttrValue => p.AttrValue,
        Token.Markup => p.Markup,
        Token.Punct => p.Punct,
        _ => p.Plain
    };

    // ─────────────── C# ───────────────

    private static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "async", "await", "base", "bool", "break", "case", "catch", "class", "const", "continue",
        "default", "do", "double", "else", "enum", "false", "finally", "for", "foreach", "if", "in", "int", "interface",
        "internal", "is", "new", "null", "object", "out", "override", "private", "protected", "public", "readonly",
        "record", "return", "sealed", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof",
        "using", "var", "void", "when", "while", "with", "init", "get", "set", "nameof", "partial", "params", "ref"
    ];

    [GeneratedRegex("""
        (?<comment>//[^\n]*|/\*.*?\*/)
        |(?<string>\$?@?"(?:""|\\.|[^"\\\n])*"|'(?:\\.|[^'\\])')
        |(?<attr>^\s*\[[A-Za-z][A-Za-z0-9]*(?=[\](]))
        |(?<number>\b\d+(?:\.\d+)?[fFdDmM]?\b)
        |(?<word>[@A-Za-z_][A-Za-z0-9_]*)
        """, RegexOptions.IgnorePatternWhitespace | RegexOptions.Singleline | RegexOptions.Multiline)]
    private static partial Regex CSharpPattern();

    private static IEnumerable<(string, Token)> TokenizeCSharp(string code)
    {
        var index = 0;
        string? previousWord = null;

        foreach (Match m in CSharpPattern().Matches(code))
        {
            if (m.Index > index)
            {
                var between = code[index..m.Index];
                yield return (between, Token.Plain);
                if (between.Trim().Length > 0) previousWord = null;
            }

            if (m.Groups["comment"].Success) yield return (m.Value, Token.Comment);
            else if (m.Groups["string"].Success) yield return (m.Value, Token.String);
            else if (m.Groups["attr"].Success)
            {
                var bracket = m.Value.IndexOf('[');
                yield return (m.Value[..(bracket + 1)], Token.Plain);
                yield return (m.Value[(bracket + 1)..], Token.Attribute);
            }
            else if (m.Groups["number"].Success) yield return (m.Value, Token.Number);
            else
            {
                var word = m.Value;
                Token kind;
                if (Keywords.Contains(word)) kind = Token.Keyword;
                else if (char.IsUpper(word[0]) && (previousWord is "new" or "class" or "record" or "is" or "as" or "typeof" or "nameof"
                                                    || IsFollowedByGenericOrSpaceIdentifier(code, m.Index + word.Length)
                                                    || IsTypeLike(word)))
                    kind = Token.Type;
                else kind = Token.Plain;

                yield return (word, kind);
                previousWord = word;
            }

            index = m.Index + m.Length;
        }

        if (index < code.Length) yield return (code[index..], Token.Plain);
    }

    private static readonly HashSet<string> KnownTypes =
    [
        "MessageBoxOptions", "MessageBoxResult", "MessageBoxIcon", "MessageBoxButtons", "MessageBoxButtonDefinition",
        "ButtonStyle", "DialogResult", "ToastOptions", "ToastType", "ToastPosition", "ProgressOptions", "TimeSpan",
        "Task", "CancellationTokenSource", "CancellationToken", "Colors", "Color", "Geometry", "MessageBoxBuilder",
        "Exception", "File", "Path", "Math", "Thickness", "StackPanel", "TextBlock", "RadioButton", "IMessageBoxService",
        "IToastService", "IFluentDialogThemeService", "ServiceCollection", "MessageBoxTheme", "DialogStrings",
        "FluentMessageBoxOptions", "RelayCommand", "Regex", "Environment", "IProgressController", "Uri"
    ];

    private static bool IsTypeLike(string word) => KnownTypes.Contains(word);

    private static bool IsFollowedByGenericOrSpaceIdentifier(string code, int position) =>
        position < code.Length && code[position] == '<';

    // ─────────────── XAML ───────────────

    [GeneratedRegex("""
        (?<comment><!--.*?-->)
        |(?<tagopen></?)(?<tagname>[A-Za-z][\w:.]*)
        |(?<attrname>[A-Za-z][\w:.]*)(?<eq>=)(?<value>"[^"]*")
        |(?<tagclose>/?>)
        """, RegexOptions.IgnorePatternWhitespace | RegexOptions.Singleline)]
    private static partial Regex XamlPattern();

    [GeneratedRegex(@"(\{)(\w+)([^}]*)(\})")]
    private static partial Regex MarkupExtension();

    private static IEnumerable<(string, Token)> TokenizeXaml(string code)
    {
        var index = 0;
        foreach (Match m in XamlPattern().Matches(code))
        {
            if (m.Index > index) yield return (code[index..m.Index], Token.Plain);

            if (m.Groups["comment"].Success) yield return (m.Value, Token.Comment);
            else if (m.Groups["tagname"].Success)
            {
                yield return (m.Groups["tagopen"].Value, Token.Punct);
                yield return (m.Groups["tagname"].Value, Token.Tag);
            }
            else if (m.Groups["attrname"].Success)
            {
                yield return (m.Groups["attrname"].Value, Token.AttrName);
                yield return ("=", Token.Punct);
                foreach (var part in TokenizeValue(m.Groups["value"].Value)) yield return part;
            }
            else yield return (m.Value, Token.Punct);

            index = m.Index + m.Length;
        }

        if (index < code.Length) yield return (code[index..], Token.Plain);
    }

    private static IEnumerable<(string, Token)> TokenizeValue(string value)
    {
        var markup = MarkupExtension().Match(value);
        if (!markup.Success)
        {
            yield return (value, Token.AttrValue);
            yield break;
        }

        yield return (value[..markup.Index], Token.AttrValue);
        yield return (markup.Groups[1].Value, Token.Punct);
        yield return (markup.Groups[2].Value, Token.Markup);
        yield return (markup.Groups[3].Value, Token.AttrName);
        yield return (markup.Groups[4].Value, Token.Punct);
        yield return (value[(markup.Index + markup.Length)..], Token.AttrValue);
    }
}
