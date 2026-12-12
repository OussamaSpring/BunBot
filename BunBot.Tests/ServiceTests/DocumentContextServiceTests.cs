using BunBot.Services.Documents;

namespace BunBot.Tests.ServiceTests;

public class DocumentContextServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly DocumentContextService _service;

    public DocumentContextServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "BunBotTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _service = new DocumentContextService(new IDocumentExtractor[]
        {
            new PlainTextExtractor(),
            new DocxTextExtractor(),
            new PdfTextExtractor()
        });
    }

    [Fact]
    public async Task BuildContextAsync_ExtractsPlainTextAndReportsMissingFile()
    {
        var txtPath = Path.Combine(_tempDir, "notes.txt");
        await File.WriteAllTextAsync(txtPath, "BunBot offline notes");
        var missingPath = Path.Combine(_tempDir, "missing.pdf");

        var result = await _service.BuildContextAsync(new[] { txtPath, missingPath }, modelContextSize: 4096);

        Assert.Contains("[Attached file: notes.txt]", result.FormattedContext);
        Assert.Contains("BunBot offline notes", result.FormattedContext);
        Assert.Single(result.Warnings);
        Assert.Contains("missing.pdf", result.Warnings[0]);
    }

    [Fact]
    public async Task BuildContextAsync_TruncatesOversizedDocument()
    {
        var largePath = Path.Combine(_tempDir, "large.txt");
        await File.WriteAllTextAsync(largePath, new string('A', 10000));

        var result = await _service.BuildContextAsync(new[] { largePath }, modelContextSize: 500);

        Assert.True(result.WasTruncated);
        Assert.Contains("[truncated due to model context limit]", result.FormattedContext);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}
