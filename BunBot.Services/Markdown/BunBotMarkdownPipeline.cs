using Markdig;
using Markdig.Syntax;
using System.Text;
using System.Text.RegularExpressions;

namespace BunBot.Services.Markdown;

public sealed record ParsedMarkdown(MarkdownDocument Document, string ProcessedText);

public static class BunBotMarkdownPipeline
{
    private static readonly Regex UnwrappedMathEnvironmentRegex = new(
        @"(?s)\\begin\{(aligned|align\*?|equation\*?|gather\*?)\}(.+?)\\end\{\1\}",
        RegexOptions.Compiled);

    private static readonly Regex MathEnvironmentWrapperRegex = new(
        @"\\(?:begin|end)\{(?:aligned|align\*?|equation\*?|gather\*?)\}",
        RegexOptions.Compiled);

    private static readonly Regex LatexRowBreakRegex = new(
        @"\\\\",
        RegexOptions.Compiled);

    public static MarkdownPipeline Pipeline { get; } = new MarkdownPipelineBuilder()
        .UseEmphasisExtras()
        .UsePipeTables()
        .UseTaskLists()
        .UseAutoLinks()
        .UseMathematics()
        .Build();

    public static ParsedMarkdown Parse(string? markdown)
    {
        var input = markdown ?? string.Empty;
        var processed = NormalizeMathDelimiters(input);
        var document = Markdig.Markdown.Parse(processed, Pipeline);
        return new ParsedMarkdown(document, processed);
    }

    public static string GetBlockSource(Block block, string processedText)
    {
        if (block.Span.IsEmpty || block.Span.Start < 0 || block.Span.Start >= processedText.Length)
            return string.Empty;

        var start = block.Span.Start;
        var end = Math.Min(block.Span.End, processedText.Length - 1);
        if (end < start)
            return string.Empty;

        return processedText.Substring(start, end - start + 1);
    }

    public static string GetBlockCacheKey(Block block, string processedText)
    {
        var typeName = block.GetType().Name;
        if (block is FencedCodeBlock fcb)
            return $"{typeName}:{fcb.Info ?? string.Empty}:{GetBlockSource(block, processedText)}";

        return $"{typeName}:{GetBlockSource(block, processedText)}";
    }

    public static bool IsLatexCodeBlock(string? language, string content)
    {
        if (!string.IsNullOrWhiteSpace(language))
        {
            var lang = language.Trim();
            if (lang.Equals("latex", StringComparison.OrdinalIgnoreCase) ||
                lang.Equals("tex", StringComparison.OrdinalIgnoreCase) ||
                lang.Equals("math", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        return content.Contains("\\begin{", StringComparison.Ordinal) ||
               content.Contains("\\frac{", StringComparison.Ordinal) ||
               content.Contains("\\int", StringComparison.Ordinal) ||
               content.Contains("\\oint", StringComparison.Ordinal);
    }

    public static IReadOnlyList<string> NormalizeLatexLines(string latex)
    {
        if (string.IsNullOrWhiteSpace(latex))
            return Array.Empty<string>();

        var trimmed = MathEnvironmentWrapperRegex.Replace(latex, string.Empty);
        trimmed = trimmed
            .Replace(@"\displaystyle", string.Empty, StringComparison.Ordinal)
            .Replace(@"\limits", string.Empty, StringComparison.Ordinal);

        var lines = LatexRowBreakRegex.Split(trimmed)
            .Select(p => p
                .Replace("&=", "=", StringComparison.Ordinal)
                .Replace("=&", "=", StringComparison.Ordinal)
                .Replace("&", " ", StringComparison.Ordinal)
                .Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .ToList();

        return lines.Count > 0 ? lines : new List<string> { latex.Trim() };
    }

    /// <summary>
    /// Converts common LLM LaTeX delimiters (\(...\), \[...\], and standalone \begin{aligned}...)
    /// to Markdig Mathematics syntax ($...$ and $$...$$) while skipping fenced code blocks,
    /// inline code spans, and existing $$...$$ math blocks.
    /// </summary>
    public static string NormalizeMathDelimiters(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        // Fast path: nothing to normalize if there are no backslashes
        if (!input.Contains('\\'))
            return input;

        var sb = new StringBuilder(input.Length + 16);
        int i = 0;
        int len = input.Length;
        bool atLineStart = true;

        while (i < len)
        {
            // 1. Skip fenced code blocks (``` or ~~~ at start of line, up to 3 leading spaces)
            if (atLineStart)
            {
                int spaceEnd = i;
                while (spaceEnd < len && spaceEnd - i < 3 && input[spaceEnd] == ' ')
                    spaceEnd++;

                if (spaceEnd < len && (input[spaceEnd] == '`' || input[spaceEnd] == '~'))
                {
                    char fenceChar = input[spaceEnd];
                    int fenceEnd = spaceEnd;
                    while (fenceEnd < len && input[fenceEnd] == fenceChar)
                        fenceEnd++;

                    int fenceLen = fenceEnd - spaceEnd;
                    if (fenceLen >= 3)
                    {
                        int closeIndex = FindClosingFence(input, fenceEnd, fenceChar, fenceLen);
                        sb.Append(input, i, closeIndex - i);
                        atLineStart = closeIndex > 0 && (input[closeIndex - 1] == '\n');
                        i = closeIndex;
                        continue;
                    }
                }
            }

            // 2. Skip inline code spans (`...`)
            if (input[i] == '`')
            {
                int tickEnd = i;
                while (tickEnd < len && input[tickEnd] == '`')
                    tickEnd++;

                int tickLen = tickEnd - i;
                int closeTick = FindClosingBackticks(input, tickEnd, tickLen);
                if (closeTick >= 0)
                {
                    int spanEnd = closeTick + tickLen;
                    sb.Append(input, i, spanEnd - i);
                    atLineStart = input[spanEnd - 1] == '\n';
                    i = spanEnd;
                    continue;
                }

                // Unmatched backticks: emit verbatim
                sb.Append(input, i, tickLen);
                atLineStart = false;
                i = tickEnd;
                continue;
            }

            // 3. Skip existing $$...$$ blocks verbatim
            if (input[i] == '$' && i + 1 < len && input[i + 1] == '$')
            {
                int closeDollar = input.IndexOf("$$", i + 2, StringComparison.Ordinal);
                if (closeDollar >= 0)
                {
                    int blockEnd = closeDollar + 2;
                    sb.Append(input, i, blockEnd - i);
                    atLineStart = input[blockEnd - 1] == '\n';
                    i = blockEnd;
                    continue;
                }
            }

            // 4. Convert \[ ... \] to block $$ ... $$
            if (input[i] == '\\' && i + 1 < len && input[i + 1] == '[')
            {
                int closeBracket = input.IndexOf(@"\]", i + 2, StringComparison.Ordinal);
                if (closeBracket >= 0)
                {
                    var body = input.Substring(i + 2, closeBracket - (i + 2)).Trim();
                    if (sb.Length > 0 && sb[^1] != '\n')
                        sb.Append('\n');
                    sb.Append("$$\n").Append(body).Append("\n$$");
                    int after = closeBracket + 2;
                    if (after < len && input[after] != '\n' && input[after] != '\r')
                        sb.Append('\n');
                    atLineStart = sb[^1] == '\n';
                    i = after;
                    continue;
                }
            }

            // 5. Convert \( ... \) to inline $...$
            if (input[i] == '\\' && i + 1 < len && input[i + 1] == '(')
            {
                int closeParen = input.IndexOf(@"\)", i + 2, StringComparison.Ordinal);
                if (closeParen >= 0)
                {
                    var body = input.Substring(i + 2, closeParen - (i + 2)).Trim();
                    sb.Append('$').Append(body).Append('$');
                    i = closeParen + 2;
                    atLineStart = false;
                    continue;
                }
            }

            // 6. Wrap standalone \begin{aligned|align*|equation*|gather*}...\end{...} in $$...$$
            if (input[i] == '\\' && i + 6 < len && string.Compare(input, i, @"\begin{", 0, 7, StringComparison.Ordinal) == 0)
            {
                var envMatch = UnwrappedMathEnvironmentRegex.Match(input, i);
                if (envMatch.Success && envMatch.Index == i)
                {
                    if (sb.Length > 0 && sb[^1] != '\n')
                        sb.Append('\n');
                    sb.Append("$$\n").Append(envMatch.Value.Trim()).Append("\n$$");
                    int after = i + envMatch.Length;
                    if (after < len && input[after] != '\n' && input[after] != '\r')
                        sb.Append('\n');
                    atLineStart = sb[^1] == '\n';
                    i = after;
                    continue;
                }
            }

            char ch = input[i];
            sb.Append(ch);
            atLineStart = ch == '\n';
            i++;
        }

        return sb.ToString();
    }

    private static int FindClosingFence(string input, int searchStart, char fenceChar, int minFenceLen)
    {
        int len = input.Length;
        int pos = input.IndexOf('\n', searchStart);
        if (pos < 0)
            return len; // Unclosed fence reaches end of text (common during streaming)

        pos++; // Move to start of next line
        while (pos < len)
        {
            int lineEnd = input.IndexOf('\n', pos);
            int nextPos = lineEnd < 0 ? len : lineEnd + 1;

            int p = pos;
            while (p < len && p - pos < 3 && input[p] == ' ')
                p++;

            int fenceStart = p;
            while (p < len && input[p] == fenceChar)
                p++;

            if (p - fenceStart >= minFenceLen)
            {
                // Ensure only trailing whitespace on closing fence line
                bool onlyWs = true;
                int checkEnd = lineEnd < 0 ? len : lineEnd;
                for (int q = p; q < checkEnd; q++)
                {
                    if (input[q] != ' ' && input[q] != '\t' && input[q] != '\r')
                    {
                        onlyWs = false;
                        break;
                    }
                }

                if (onlyWs)
                    return nextPos;
            }

            pos = nextPos;
        }

        return len;
    }

    private static int FindClosingBackticks(string input, int searchStart, int tickLen)
    {
        int len = input.Length;
        int i = searchStart;
        while (i < len)
        {
            if (input[i] == '`')
            {
                int start = i;
                while (i < len && input[i] == '`')
                    i++;
                if (i - start == tickLen)
                    return start;
                continue;
            }
            i++;
        }

        return -1;
    }
}
