using System.Text;
using UglyToad.PdfPig;

namespace BunBot.Services.Documents;

public class PdfTextExtractor : IDocumentExtractor
{
    public bool CanExtract(string extension)
        => string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase);

    public Task<string> ExtractTextAsync(string filePath, CancellationToken ct = default)
        => ExtractTextAsync(filePath, int.MaxValue, ct);

    public Task<string> ExtractTextAsync(string filePath, int maxChars, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            using var pdf = PdfDocument.Open(filePath);
            var sb = new StringBuilder();

            foreach (var page in pdf.GetPages())
            {
                ct.ThrowIfCancellationRequested();
                var text = page.Text;
                if (!string.IsNullOrWhiteSpace(text))
                    sb.AppendLine(text);

                if (sb.Length >= maxChars)
                    break;
            }

            return sb.ToString().Trim();
        }, ct);
    }
}
