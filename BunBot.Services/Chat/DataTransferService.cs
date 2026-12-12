using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using System.Text.Json;

namespace BunBot.Services.Chat;

public class DataTransferService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly IChatRepository _chatRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IModelRepository _modelRepository;

    public DataTransferService(
        IChatRepository chatRepository,
        IMessageRepository messageRepository,
        IModelRepository modelRepository)
    {
        _chatRepository = chatRepository;
        _messageRepository = messageRepository;
        _modelRepository = modelRepository;
    }

    public async Task ExportChatsAsync(string filePath, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var chats = (await _chatRepository.GetAllAsync()).ToList();
        var allModels = (await _modelRepository.GetAllAsync()).ToDictionary(m => m.Id);

        var exportedChats = new List<ExportedChat>();
        var referencedModelIds = new HashSet<string>();

        foreach (var chat in chats)
        {
            ct.ThrowIfCancellationRequested();
            referencedModelIds.Add(chat.ModelId);

            var messages = (await _messageRepository.GetByChatIdAsync(chat.Id))
                .Select(m => new ExportedMessage
                {
                    Id = m.Id,
                    Role = m.Role,
                    Content = m.Content,
                    CreatedAt = m.CreatedAt
                })
                .ToList();

            exportedChats.Add(new ExportedChat
            {
                Id = chat.Id,
                Title = chat.Title,
                ModelId = chat.ModelId,
                CreatedAt = chat.CreatedAt,
                UpdatedAt = chat.UpdatedAt,
                Messages = messages
            });
        }

        var exportedModels = referencedModelIds
            .Where(allModels.ContainsKey)
            .Select(id =>
            {
                var m = allModels[id];
                return new ModelMetadata
                {
                    Id = m.Id,
                    Name = m.Name,
                    FileName = m.FileName,
                    FolderPath = string.Empty,
                    ContextSize = m.ContextSize,
                    Temperature = m.Temperature,
                    MaxTokens = m.MaxTokens,
                    Threads = m.Threads,
                    GpuLayers = m.GpuLayers,
                    SizeBytes = m.SizeBytes,
                    ParameterSize = m.ParameterSize,
                    Description = m.Description,
                    Rating = m.Rating,
                    DownloadUrl = m.DownloadUrl,
                    Tags = m.Tags,
                    IsDownloaded = false,
                    CreatedAt = m.CreatedAt
                };
            })
            .ToList();

        var bundle = new ExportBundle
        {
            SchemaVersion = 1,
            AppVersion = "1.0.0",
            ExportedAt = DateTime.UtcNow,
            Models = exportedModels,
            Chats = exportedChats
        };

        var json = JsonSerializer.Serialize(bundle, JsonOptions);
        await File.WriteAllTextAsync(filePath, json, ct);
    }

    public async Task<int> ImportChatsAsync(string filePath, CancellationToken ct = default)
    {
        var json = await File.ReadAllTextAsync(filePath, ct);
        var bundle = JsonSerializer.Deserialize<ExportBundle>(json, JsonOptions)
            ?? throw new InvalidDataException("Invalid BunBot export file.");

        if (bundle.SchemaVersion != 1)
            throw new InvalidDataException($"Unsupported export schema version: {bundle.SchemaVersion}.");

        var models = bundle.Models.ToList();
        var knownModelIds = models.Select(m => m.Id).ToHashSet();

        var chats = new List<BunBot.Models.Chat>();
        var messages = new List<Message>();

        foreach (var c in bundle.Chats)
        {
            if (string.IsNullOrWhiteSpace(c.Id) || string.IsNullOrWhiteSpace(c.ModelId))
                continue;

            if (knownModelIds.Add(c.ModelId))
            {
                models.Add(new ModelMetadata
                {
                    Id = c.ModelId,
                    Name = c.ModelId,
                    IsDownloaded = false
                });
            }

            chats.Add(new BunBot.Models.Chat
            {
                Id = c.Id,
                Title = string.IsNullOrWhiteSpace(c.Title) ? "New Chat" : c.Title,
                ModelId = c.ModelId,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            });

            foreach (var m in c.Messages)
            {
                if (string.IsNullOrWhiteSpace(m.Id))
                    continue;

                messages.Add(new Message
                {
                    Id = m.Id,
                    ChatId = c.Id,
                    Role = m.Role,
                    Content = m.Content,
                    CreatedAt = m.CreatedAt
                });
            }
        }

        return await _chatRepository.ImportBundleAsync(models, chats, messages);
    }

    private sealed class ExportBundle
    {
        public int SchemaVersion { get; set; }
        public string AppVersion { get; set; } = string.Empty;
        public DateTime ExportedAt { get; set; }
        public List<ModelMetadata> Models { get; set; } = new();
        public List<ExportedChat> Chats { get; set; } = new();
    }

    private sealed class ExportedChat
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string ModelId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<ExportedMessage> Messages { get; set; } = new();
    }

    private sealed class ExportedMessage
    {
        public string Id { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
