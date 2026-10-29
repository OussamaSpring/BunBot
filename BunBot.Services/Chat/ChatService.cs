using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using BunBot.Services.Models;
using BunBot.Services.Runtime;
using System.Text;

namespace BunBot.Services.Chat;

public class ChatService
{
    private readonly IChatRepository _chatRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IModelRuntime _runtime;
    private readonly ModelRegistry _registry;

    // Fired after every streamed token so ViewModels can update live
    public event Action<string>? TokenReceived;
    public event Action? InferenceCompleted;
    public event Action<string>? InferenceError;

    public ChatService(IChatRepository chatRepository,
        IMessageRepository messageRepository,
        IModelRuntime runtime,
        ModelRegistry registry)
    {
        _chatRepository = chatRepository;
        _messageRepository = messageRepository;
        _runtime = runtime;
        _registry = registry;
    }

    // ── Chat CRUD ────────────────────────────────────────────

    public async Task<IEnumerable<BunBot.Models.Chat>> GetAllChatsAsync()
        => await _chatRepository.GetAllAsync();

    public async Task<IEnumerable<BunBot.Models.Chat>> SearchChatsAsync(string query)
        => await _chatRepository.SearchAsync(query);

    public async Task<BunBot.Models.Chat> CreateChatAsync(string modelId)
    {
        var chat = new BunBot.Models.Chat
        {
            Id = Guid.NewGuid().ToString(),
            Title = "New Chat",
            ModelId = modelId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await _chatRepository.AddAsync(chat);
        return chat;
    }

    public async Task RenameChatAsync(string chatId, string newTitle)
        => await _chatRepository.UpdateTitleAsync(chatId, newTitle);

    public async Task DeleteChatAsync(string chatId)
        => await _chatRepository.DeleteAsync(chatId);

    public async Task DeleteAllChatsAsync()
    {
        var chats = await _chatRepository.GetAllAsync();
        foreach (var chat in chats)
            await _chatRepository.DeleteAsync(chat.Id);
    }

    // ── Messages ─────────────────────────────────────────────

    public async Task<IEnumerable<Message>> GetMessagesAsync(string chatId)
        => await _messageRepository.GetByChatIdAsync(chatId);

    // ── Inference ────────────────────────────────────────────

    public async Task SendMessageAsync(string chatId, string userContent,
        double temperature, int maxTokens, CancellationToken ct = default)
    {
        // 1. Save user message
        var userMessage = new Message
        {
            Id = Guid.NewGuid().ToString(),
            ChatId = chatId,
            Role = "user",
            Content = userContent,
            CreatedAt = DateTime.UtcNow
        };
        await _messageRepository.AddAsync(userMessage);
        await _chatRepository.UpdateTimestampAsync(chatId);

        // 2. Auto-title chat on first message
        var allMessages = (await _messageRepository.GetByChatIdAsync(chatId)).ToList();
        if (allMessages.Count == 1)
        {
            var autoTitle = userContent.Length > 40
                ? userContent[..40] + "..."
                : userContent;
            await _chatRepository.UpdateTitleAsync(chatId, autoTitle);
        }

        // 3. Build history for context
        var history = allMessages.Select(m => (m.Role, m.Content)).ToList();

        // 4. Stream inference
        var fullResponse = new StringBuilder();

        try
        {
            await foreach (var token in _runtime.InferAsync(history, maxTokens, ct))
            {
                fullResponse.Append(token);
                TokenReceived?.Invoke(token);
            }
        }
        catch (OperationCanceledException)
        {
            // User cancelled — save whatever we got
        }
        catch (Exception ex)
        {
            InferenceError?.Invoke(ex.Message);
            return;
        }

        // 5. Save assistant message
        var assistantMessage = new Message
        {
            Id = Guid.NewGuid().ToString(),
            ChatId = chatId,
            Role = "assistant",
            Content = fullResponse.ToString(),
            CreatedAt = DateTime.UtcNow
        };
        await _messageRepository.AddAsync(assistantMessage);
        await _chatRepository.UpdateTimestampAsync(chatId);

        InferenceCompleted?.Invoke();
    }

    // ── Temporary chat (no persistence) ──────────────────────

    public async IAsyncEnumerable<string> SendTemporaryMessageAsync(
        List<(string Role, string Content)> history,
        string userContent, double temperature, int maxTokens,
        CancellationToken ct = default)
    {
        history.Add(("user", userContent));

        await foreach (var token in _runtime.InferAsync(history, maxTokens, ct))
        {
            if (ct.IsCancellationRequested) yield break;
            yield return token;
        }
    }

    // ── Model loading ─────────────────────────────────────────

    public async Task LoadModelAsync(string modelId, CancellationToken ct = default)
    {
        var model = await _registry.GetModelByIdAsync(modelId)
            ?? throw new InvalidOperationException($"Model '{modelId}' not found.");

        if (!model.IsDownloaded)
            throw new InvalidOperationException($"Model '{modelId}' is not downloaded.");

        await _runtime.LoadModelAsync(
            modelId, model.FullModelPath,
            model.ContextSize, model.Threads,
            model.GpuLayers, ct);
    }
}