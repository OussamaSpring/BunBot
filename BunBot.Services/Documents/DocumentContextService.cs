using System.Text;
using System.Text.RegularExpressions;

namespace BunBot.Services.Documents;

public sealed record DocumentContextResult(
    string FormattedContext,
    bool WasTruncated,
    IReadOnlyList<string> Warnings);

public class DocumentContextService
{
    private readonly IReadOnlyList<IDocumentExtractor> _extractors;

    public DocumentContextService(IEnumerable<IDocumentExtractor> extractors)
    {
        _extractors = extractors.ToList();
    }

    public bool IsSupported(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return !string.IsNullOrEmpty(ext) && _extractors.Any(e => e.CanExtract(ext));
    }

    public async Task<DocumentContextResult> BuildContextAsync(
        IEnumerable<string> filePaths,
        int modelContextSize,
        CancellationToken ct = default)
    {
        var paths = filePaths.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        if (paths.Count == 0)
            return new DocumentContextResult(string.Empty, false, Array.Empty<string>());

        // Keep attachment prompt budget CPU-friendly (~1,000–1,500 tokens) to minimize prefill latency
        int maxTotalChars = Math.Clamp(modelContextSize, 2000, 6000);
        var warnings = new List<string>();
        var sb = new StringBuilder();
        bool wasTruncated = false;

        foreach (var path in paths)
        {
            ct.ThrowIfCancellationRequested();

            var fileName = Path.GetFileName(path);
            if (!File.Exists(path))
            {
                warnings.Add($"File not found: {fileName}");
                continue;
            }

            var ext = Path.GetExtension(path);
            var extractor = _extractors.FirstOrDefault(e => e.CanExtract(ext));
            if (extractor == null)
            {
                warnings.Add($"Unsupported file format: {fileName}");
                continue;
            }

            int remaining = maxTotalChars - sb.Length;
            if (remaining <= 200)
            {
                wasTruncated = true;
                warnings.Add($"Skipped {fileName} because the model context budget was reached.");
                break;
            }

            string text;
            try
            {
                // Read slightly above remaining budget so we can still detect truncation accurately
                var raw = await extractor.ExtractTextAsync(path, Math.Min(int.MaxValue, remaining + 512), ct);
                text = NormalizeWhitespace(raw);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                warnings.Add($"Failed to read {fileName}: {ex.Message}");
                continue;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                warnings.Add($"No readable text found in {fileName}.");
                continue;
            }

            if (text.Length > remaining)
            {
                text = text[..remaining] + "\n...[truncated due to model context limit]";
                wasTruncated = true;
                warnings.Add($"{fileName} was truncated to fit the model context window.");
            }

            sb.AppendLine($"[Attached file: {fileName}]");
            sb.AppendLine(text);
            sb.AppendLine($"[/Attached file]");
            sb.AppendLine();
        }

        return new DocumentContextResult(sb.ToString().Trim(), wasTruncated, warnings);
    }

    private static string NormalizeWhitespace(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var collapsedSpaces = Regex.Replace(input, @"[ \t]{2,}", " ");
        var collapsedLines = Regex.Replace(collapsedSpaces, @"(\r?\n){3,}", "\n\n");
        return collapsedLines.Trim();
    }
}
