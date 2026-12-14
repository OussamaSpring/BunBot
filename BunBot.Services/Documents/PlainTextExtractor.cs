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

    public async Task<string> ExtractTextAsync(string filePath, int maxChars, CancellationToken ct = default)
    {
        if (maxChars == int.MaxValue)
            return await File.ReadAllTextAsync(filePath, ct);

        using var reader = new StreamReader(filePath);
        var buffer = new char[maxChars];
        int totalRead = 0;
        while (totalRead < maxChars)
        {
            ct.ThrowIfCancellationRequested();
            int read = await reader.ReadAsync(buffer.AsMemory(totalRead, maxChars - totalRead), ct);
            if (read == 0)
                break;
            totalRead += read;
        }
        return new string(buffer, 0, totalRead);
    }
}
