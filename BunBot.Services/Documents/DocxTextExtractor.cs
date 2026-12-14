using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Text;

namespace BunBot.Services.Documents;

public class DocxTextExtractor : IDocumentExtractor
{
    public bool CanExtract(string extension)
        => string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase);

    public Task<string> ExtractTextAsync(string filePath, CancellationToken ct = default)
        => ExtractTextAsync(filePath, int.MaxValue, ct);

    public Task<string> ExtractTextAsync(string filePath, int maxChars, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            using var document = WordprocessingDocument.Open(filePath, isEditable: false);
            var body = document.MainDocumentPart?.Document?.Body;
            if (body == null)
                return string.Empty;

            var sb = new StringBuilder();
            foreach (var element in body.ChildElements)
            {
                ct.ThrowIfCancellationRequested();

                if (element is Paragraph paragraph)
                {
                    var text = paragraph.InnerText;
                    if (!string.IsNullOrWhiteSpace(text))
                        sb.AppendLine(text);
                }
                else if (element is Table table)
                {
                    foreach (var row in table.Elements<TableRow>())
                    {
                        var cells = row.Elements<TableCell>()
                            .Select(c => c.InnerText.Trim())
                            .Where(t => !string.IsNullOrEmpty(t));
                        var line = string.Join(" | ", cells);
                        if (!string.IsNullOrWhiteSpace(line))
                            sb.AppendLine(line);

                        if (sb.Length >= maxChars)
                            break;
                    }
                }

                if (sb.Length >= maxChars)
                    break;
            }

            return sb.ToString().Trim();
        }, ct);
    }
}
