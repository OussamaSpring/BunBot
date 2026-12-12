using BunBot.Data.Database;
using BunBot.Data.Repositories;
using BunBot.Models;
using BunBot.Services.Chat;

namespace BunBot.Tests.ServiceTests;

public class DataTransferServiceTests : IDisposable
{
    private readonly string _tempDir;

    public DataTransferServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "BunBotTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task ExportAndImport_RoundTripsChatsAndMessagesIdempotently()
    {
        var sourceConn = new DatabaseConnection(Path.Combine(_tempDir, "source.db"));
        new DatabaseInitializer(sourceConn).Initialize();
        var sourceService = new DataTransferService(
            new ChatRepository(sourceConn),
            new MessageRepository(sourceConn),
            new ModelRepository(sourceConn));

        await new ModelRepository(sourceConn).AddAsync(new ModelMetadata
        {
            Id = "phi-3",
            Name = "Phi-3-mini",
            IsDownloaded = true,
            FolderPath = @"C:\fake\path"
        });
        await new ChatRepository(sourceConn).AddAsync(new Chat { Id = "c1", Title = "First", ModelId = "phi-3" });
        await new MessageRepository(sourceConn).AddAsync(new Message { Id = "m1", ChatId = "c1", Role = "user", Content = "Hi" });
        await new MessageRepository(sourceConn).AddAsync(new Message { Id = "m2", ChatId = "c1", Role = "assistant", Content = "Hello!" });

        var exportFile = Path.Combine(_tempDir, "export.json");
        await sourceService.ExportChatsAsync(exportFile);

        var targetConn = new DatabaseConnection(Path.Combine(_tempDir, "target.db"));
        new DatabaseInitializer(targetConn).Initialize();
        var targetChatRepo = new ChatRepository(targetConn);
        var targetMsgRepo = new MessageRepository(targetConn);
        var targetService = new DataTransferService(targetChatRepo, targetMsgRepo, new ModelRepository(targetConn));

        int importedFirst = await targetService.ImportChatsAsync(exportFile);
        int importedSecond = await targetService.ImportChatsAsync(exportFile);

        Assert.Equal(1, importedFirst);
        Assert.Equal(0, importedSecond);

        var importedMessages = (await targetMsgRepo.GetByChatIdAsync("c1")).ToList();
        Assert.Equal(2, importedMessages.Count);
        Assert.Equal("Hello!", importedMessages[1].Content);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}
