namespace BunBot.Services.Documents;

public interface IDocumentExtractor
{
    bool CanExtract(string extension);
    Task<string> ExtractTextAsync(string filePath, CancellationToken ct = default);

    Task<string> ExtractTextAsync(string filePath, int maxChars, CancellationToken ct = default)
        => ExtractTextAsync(filePath, ct);
}
