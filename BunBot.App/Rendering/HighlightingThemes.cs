using ICSharpCode.AvalonEdit.Highlighting;
using System.Windows.Media;

namespace BunBot.App.Rendering;

/// <summary>
/// Resolves AvalonEdit syntax definitions by language alias and applies
/// BunBot's Light/Dark Material 3 palettes to highlighting token colors.
/// </summary>
public static class HighlightingThemes
{
    private static readonly Dictionary<string, string> LanguageAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["py"] = "Python",
        ["python"] = "Python",
        ["python3"] = "Python",
        ["js"] = "JavaScript",
        ["javascript"] = "JavaScript",
        ["mjs"] = "JavaScript",
        ["cjs"] = "JavaScript",
        ["jsx"] = "JavaScript",
        ["ts"] = "JavaScript",
        ["typescript"] = "JavaScript",
        ["tsx"] = "JavaScript",
        ["json"] = "JavaScript",
        ["jsonc"] = "JavaScript",
        ["cs"] = "C#",
        ["csharp"] = "C#",
        ["c#"] = "C#",
        ["dotnet"] = "C#",
        ["cpp"] = "C++",
        ["c++"] = "C++",
        ["cc"] = "C++",
        ["cxx"] = "C++",
        ["c"] = "C++",
        ["h"] = "C++",
        ["hpp"] = "C++",
        ["java"] = "Java",
        ["xml"] = "XML",
        ["xaml"] = "XML",
        ["svg"] = "XML",
        ["csproj"] = "XML",
        ["html"] = "HTML",
        ["htm"] = "HTML",
        ["css"] = "CSS",
        ["scss"] = "CSS",
        ["php"] = "PHP",
        ["sql"] = "SQL",
        ["ps1"] = "PowerShell",
        ["powershell"] = "PowerShell",
        ["pwsh"] = "PowerShell",
        ["md"] = "MarkDown",
        ["markdown"] = "MarkDown",
        ["vb"] = "VB",
        ["vbnet"] = "VB",
        ["boo"] = "Boo",
        ["coco"] = "Coco"
    };

    private static readonly Palette LightPalette = new(
        Comment: Color.FromRgb(0x6E, 0x61, 0x78),       // muted plum-gray
        String: Color.FromRgb(0x1E, 0x7A, 0x4E),        // crisp forest green
        Number: Color.FromRgb(0xB4, 0x53, 0x09),        // warm amber
        Keyword: Color.FromRgb(0x7C, 0x22, 0xC8),       // BunBot primary purple
        Type: Color.FromRgb(0x0E, 0x6E, 0x99),          // deep teal-blue
        Method: Color.FromRgb(0xA6, 0x1E, 0x69),        // tertiary magenta
        Preprocessor: Color.FromRgb(0x6F, 0x42, 0xC1),  // indigo
        Tag: Color.FromRgb(0x7C, 0x22, 0xC8),
        Attribute: Color.FromRgb(0xA6, 0x1E, 0x69),
        Error: Color.FromRgb(0xBA, 0x1A, 0x1A));

    private static readonly Palette DarkPalette = new(
        Comment: Color.FromRgb(0x9A, 0x8C, 0xA8),       // soft lavender-gray
        String: Color.FromRgb(0x8E, 0xD9, 0xA4),        // soft mint green
        Number: Color.FromRgb(0xF6, 0xBD, 0x79),        // soft peach-amber
        Keyword: Color.FromRgb(0xD8, 0xB4, 0xFE),       // BunBot dark primary lavender
        Type: Color.FromRgb(0x89, 0xDC, 0xEB),          // soft sky cyan
        Method: Color.FromRgb(0xF9, 0xA8, 0xD4),        // soft pink-magenta
        Preprocessor: Color.FromRgb(0xC4, 0xB5, 0xFD),  // light indigo
        Tag: Color.FromRgb(0xD8, 0xB4, 0xFE),
        Attribute: Color.FromRgb(0xF9, 0xA8, 0xD4),
        Error: Color.FromRgb(0xFF, 0xB4, 0xAB));

    public static IHighlightingDefinition? GetDefinition(string? language, bool isDark)
    {
        if (string.IsNullOrWhiteSpace(language))
            return null;

        var trimmed = language.Trim();
        var mappedName = LanguageAliases.TryGetValue(trimmed, out var alias) ? alias : trimmed;
        var definition = HighlightingManager.Instance.GetDefinition(mappedName);
        if (definition == null)
            return null;

        ApplyPalette(definition, isDark ? DarkPalette : LightPalette);
        return definition;
    }

    public static void ApplyPalette(IHighlightingDefinition definition, bool isDark)
        => ApplyPalette(definition, isDark ? DarkPalette : LightPalette);

    private static void ApplyPalette(IHighlightingDefinition definition, Palette palette)
    {
        foreach (var color in definition.NamedHighlightingColors)
        {
            var name = color.Name?.ToLowerInvariant() ?? string.Empty;
            var target = ResolveColor(name, palette);
            if (target.HasValue)
                color.Foreground = new SimpleHighlightingBrush(target.Value);
        }
    }

    private static Color? ResolveColor(string name, Palette p)
    {
        if (name.Contains("comment") || name.Contains("doccomment"))
            return p.Comment;
        if (name.Contains("string") || name.Contains("char") || name.Contains("regex") || name.Contains("verbatim"))
            return p.String;
        if (name.Contains("number") || name.Contains("digit") || name.Contains("literal"))
            return p.Number;
        if (name.Contains("preprocessor") || name.Contains("directive") || name.Contains("macro"))
            return p.Preprocessor;
        if (name.Contains("method") || name.Contains("function") || name.Contains("call"))
            return p.Method;
        if (name.Contains("attribute") || name.Contains("property"))
            return p.Attribute;
        if (name.Contains("type") || name.Contains("class") || name.Contains("struct") ||
            name.Contains("namespace") || name.Contains("interface") || name.Contains("value") ||
            name.Contains("enum") || name.Contains("entity"))
            return p.Type;
        if (name.Contains("tag") || name.Contains("element"))
            return p.Tag;
        if (name.Contains("keyword") || name.Contains("modifier") || name.Contains("operator") ||
            name.Contains("boolean") || name.Contains("control") || name.Contains("visibility") ||
            name.Contains("statement") || name.Contains("this") || name.Contains("self"))
            return p.Keyword;
        if (name.Contains("error") || name.Contains("invalid"))
            return p.Error;

        return null;
    }

    private sealed record Palette(
        Color Comment,
        Color String,
        Color Number,
        Color Keyword,
        Color Type,
        Color Method,
        Color Preprocessor,
        Color Tag,
        Color Attribute,
        Color Error);
}
