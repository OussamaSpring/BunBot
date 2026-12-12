using BunBot.Data.Database;
using BunBot.Data.Repositories;
using BunBot.Models;

namespace BunBot.Tests.RepositoryTests;

public class ChatAndMessageRepositoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ChatRepository _chatRepo;
    private readonly MessageRepository _messageRepo;
    private readonly ModelRepository _modelRepo;

    public ChatAndMessageRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "BunBotTests_" + Guid.NewGuid().ToString("N"));
        var connection = new DatabaseConnection(Path.Combine(_tempDir, "test.db"));
        new DatabaseInitializer(connection).Initialize();
        _chatRepo = new ChatRepository(connection);
        _messageRepo = new MessageRepository(connection);
        _modelRepo = new ModelRepository(connection);
    }

    [Fact]
    public async Task DeleteChat_CascadesToMessages()
    {
        await _modelRepo.AddAsync(new ModelMetadata { Id = "m1", Name = "Model 1" });
        var chat = new Chat { Id = "c1", Title = "Test Chat", ModelId = "m1" };
        await _chatRepo.AddAsync(chat);
        await _messageRepo.AddAsync(new Message { Id = "msg1", ChatId = "c1", Role = "user", Content = "Hello" });

        await _chatRepo.DeleteAsync("c1");

        var remaining = await _messageRepo.GetByChatIdAsync("c1");
        Assert.Empty(remaining);
    }

    [Fact]
    public async Task SearchAsync_MatchesTitleAndMessageContent()
    {
        await _modelRepo.AddAsync(new ModelMetadata { Id = "m1", Name = "Model 1" });
        await _chatRepo.AddAsync(new Chat { Id = "c1", Title = "Integral Lessons", ModelId = "m1" });
        await _chatRepo.AddAsync(new Chat { Id = "c2", Title = "Random", ModelId = "m1" });
        await _messageRepo.AddAsync(new Message { Id = "msg2", ChatId = "c2", Role = "assistant", Content = "Dapper SQLite query" });

        var byTitle = (await _chatRepo.SearchAsync("Integral")).ToList();
        var byContent = (await _chatRepo.SearchAsync("Dapper")).ToList();

        Assert.Single(byTitle);
        Assert.Equal("c1", byTitle[0].Id);
        Assert.Single(byContent);
        Assert.Equal("c2", byContent[0].Id);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}
