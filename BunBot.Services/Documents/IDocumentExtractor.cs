namespace BunBot.Services.Documents;

public interface IDocumentExtractor
{
    bool CanExtract(string extension);
    Task<string> ExtractTextAsync(string filePath, CancellationToken ct = default);
}
