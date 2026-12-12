using BunBot.Data.Database;
using BunBot.Data.Repositories;
using BunBot.Models;
using BunBot.Services.Chat;
using BunBot.Services.Models;
using BunBot.Services.Runtime;
using System.Runtime.CompilerServices;

namespace BunBot.Tests.ServiceTests;

public class ChatServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ChatRepository _chatRepo;
    private readonly MessageRepository _messageRepo;
    private readonly ModelRepository _modelRepo;
    private readonly FakeModelRuntime _runtime;
    private readonly ChatService _chatService;

    public ChatServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "BunBotTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        var connection = new DatabaseConnection(Path.Combine(_tempDir, "test.db"));
        new DatabaseInitializer(connection).Initialize();

        _chatRepo = new ChatRepository(connection);
        _messageRepo = new MessageRepository(connection);
        _modelRepo = new ModelRepository(connection);
        var settingsRepo = new SettingsRepository(connection);
        var registry = new ModelRegistry(_modelRepo, settingsRepo);
        _runtime = new FakeModelRuntime();

        _chatService = new ChatService(_chatRepo, _messageRepo, _runtime, registry);
    }

    [Fact]
    public async Task SendAndRegenerate_LazyLoadsModelAndReplacesLastResponse()
    {
        var fakeGguf = Path.Combine(_tempDir, "phi3.gguf");
        await File.WriteAllTextAsync(fakeGguf, "GGUF");

        await _modelRepo.AddAsync(new ModelMetadata
        {
            Id = "phi-3",
            Name = "Phi-3-mini",
            FileName = "phi3.gguf",
            FolderPath = _tempDir,
            IsDownloaded = true,
            Temperature = 0.5,
            MaxTokens = 256
        });

        var chat = await _chatService.CreateChatAsync("phi-3");

        _runtime.NextTokens = new[] { "First ", "answer" };
        await _chatService.SendMessageAsync(chat.Id, "Explain integrals", 0.5, 256);

        Assert.True(_runtime.IsModelLoaded);
        Assert.Equal("phi-3", _runtime.LoadedModelId);
        Assert.Equal(0.5, _runtime.LastTemperature);

        var updatedChat = await _chatRepo.GetByIdAsync(chat.Id);
        Assert.Equal("Explain integrals", updatedChat!.Title);

        _runtime.NextTokens = new[] { "Better ", "answer" };
        await _chatService.RegenerateLastResponseAsync(chat.Id, 0.5, 256);

        var messages = (await _messageRepo.GetByChatIdAsync(chat.Id)).ToList();
        Assert.Equal(2, messages.Count);
        Assert.Equal("Better answer", messages[1].Content);
    }

    [Fact]
    public async Task SendMessageAsync_ThrowsWhenBoundModelIsUninstalled()
    {
        await _modelRepo.AddAsync(new ModelMetadata
        {
            Id = "deleted-model",
            Name = "Deleted Model",
            IsDownloaded = false
        });
        var chat = await _chatService.CreateChatAsync("deleted-model");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _chatService.SendMessageAsync(chat.Id, "Hello", 0.7, 128));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private sealed class FakeModelRuntime : IModelRuntime
    {
        public bool IsModelLoaded { get; private set; }
        public string? LoadedModelId { get; private set; }
        public double LastTemperature { get; private set; }
        public string[] NextTokens { get; set; } = Array.Empty<string>();

        public Task LoadModelAsync(string modelId, string modelPath, int contextSize, int threads, int gpuLayers, CancellationToken ct = default)
        {
            IsModelLoaded = true;
            LoadedModelId = modelId;
            return Task.CompletedTask;
        }

        public async IAsyncEnumerable<string> InferAsync(
            IEnumerable<(string Role, string Content)> history,
            double temperature,
            int maxTokens,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            LastTemperature = temperature;
            foreach (var token in NextTokens)
            {
                await Task.Yield();
                yield return token;
            }
        }

        public void UnloadModel()
        {
            IsModelLoaded = false;
            LoadedModelId = null;
        }

        public void Dispose() => UnloadModel();
    }
}
