namespace BunBot.Services.Documents;

public class PlainTextExtractor : IDocumentExtractor
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".md", ".markdown", ".csv", ".json", ".xml", ".yaml", ".yml",
        ".log", ".cs", ".py", ".js", ".ts", ".html", ".css", ".sql"
    };

    public bool CanExtract(string extension) => SupportedExtensions.Contains(extension);

    public async Task<string> ExtractTextAsync(string filePath, CancellationToken ct = default)
        => await File.ReadAllTextAsync(filePath, ct);
}
