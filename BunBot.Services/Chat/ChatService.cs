using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using BunBot.Services.Models;
using BunBot.Services.Runtime;
using System.Runtime.CompilerServices;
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
        => await _chatRepository.DeleteAllAsync();

    // ── Messages ─────────────────────────────────────────────

    public async Task<IEnumerable<Message>> GetMessagesAsync(string chatId)
        => await _messageRepository.GetByChatIdAsync(chatId);

    // ── Inference ────────────────────────────────────────────

    public async Task SendMessageAsync(
        string chatId,
        string userContent,
        double temperature,
        int maxTokens,
        CancellationToken ct = default)
        => await SendMessageAsync(chatId, userContent, temperature, maxTokens, attachmentContext: null, ct);

    public async Task SendMessageAsync(
        string chatId,
        string userContent,
        double temperature,
        int maxTokens,
        string? attachmentContext,
        CancellationToken ct = default)
    {
        var chat = await _chatRepository.GetByIdAsync(chatId)
            ?? throw new InvalidOperationException($"Chat '{chatId}' not found.");

        await EnsureModelLoadedAsync(chat.ModelId, ct);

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

        // 3. Build history for context (injecting attached document context on the active turn)
        var history = allMessages
            .Select((m, idx) =>
            {
                var content = idx == allMessages.Count - 1 && !string.IsNullOrWhiteSpace(attachmentContext)
                    ? $"{attachmentContext}\n\n{m.Content}"
                    : m.Content;
                return (m.Role, content);
            })
            .ToList();

        await StreamAndSaveAssistantMessageAsync(chatId, history, temperature, maxTokens, ct);
    }

    public async Task RegenerateLastResponseAsync(
        string chatId,
        double temperature,
        int maxTokens,
        CancellationToken ct = default)
    {
        var chat = await _chatRepository.GetByIdAsync(chatId)
            ?? throw new InvalidOperationException($"Chat '{chatId}' not found.");

        await EnsureModelLoadedAsync(chat.ModelId, ct);

        var allMessages = (await _messageRepository.GetByChatIdAsync(chatId)).ToList();
        if (allMessages.Count > 0 && allMessages[^1].Role == "assistant")
        {
            await _messageRepository.DeleteAsync(allMessages[^1].Id);
            allMessages.RemoveAt(allMessages.Count - 1);
        }

        if (allMessages.Count == 0)
            throw new InvalidOperationException("No message available to regenerate from.");

        var history = allMessages.Select(m => (m.Role, m.Content)).ToList();
        await StreamAndSaveAssistantMessageAsync(chatId, history, temperature, maxTokens, ct);
    }

    private async Task StreamAndSaveAssistantMessageAsync(
        string chatId,
        List<(string Role, string Content)> history,
        double temperature,
        int maxTokens,
        CancellationToken ct)
    {
        var fullResponse = new StringBuilder();

        try
        {
            await foreach (var token in _runtime.InferAsync(history, temperature, maxTokens, ct))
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

    public IAsyncEnumerable<string> SendTemporaryMessageAsync(
        List<(string Role, string Content)> history,
        string userContent,
        double temperature,
        int maxTokens,
        CancellationToken ct = default)
        => SendTemporaryMessageAsync(history, userContent, temperature, maxTokens, attachmentContext: null, ct);

    public async IAsyncEnumerable<string> SendTemporaryMessageAsync(
        List<(string Role, string Content)> history,
        string userContent,
        double temperature,
        int maxTokens,
        string? attachmentContext,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var activeModel = await _registry.GetActiveModelAsync()
            ?? throw new InvalidOperationException("No model selected.");

        await EnsureModelLoadedAsync(activeModel.Id, ct);

        var promptContent = string.IsNullOrWhiteSpace(attachmentContext)
            ? userContent
            : $"{attachmentContext}\n\n{userContent}";

        history.Add(("user", promptContent));

        await foreach (var token in _runtime.InferAsync(history, temperature, maxTokens, ct))
        {
            if (ct.IsCancellationRequested) yield break;
            yield return token;
        }
    }

    public async IAsyncEnumerable<string> RegenerateTemporaryMessageAsync(
        List<(string Role, string Content)> history,
        double temperature,
        int maxTokens,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var activeModel = await _registry.GetActiveModelAsync()
            ?? throw new InvalidOperationException("No model selected.");

        await EnsureModelLoadedAsync(activeModel.Id, ct);

        if (history.Count > 0 && history[^1].Role == "assistant")
            history.RemoveAt(history.Count - 1);

        if (history.Count == 0)
            throw new InvalidOperationException("No message available to regenerate from.");

        await foreach (var token in _runtime.InferAsync(history, temperature, maxTokens, ct))
        {
            if (ct.IsCancellationRequested) yield break;
            yield return token;
        }
    }

    // ── Model loading ─────────────────────────────────────────

    public async Task<ModelMetadata> EnsureModelLoadedAsync(string modelId, CancellationToken ct = default)
    {
        var model = await _registry.GetModelByIdAsync(modelId)
            ?? throw new InvalidOperationException($"The model for this chat ('{modelId}') was not found.");

        if (!model.IsDownloaded || !File.Exists(model.FullModelPath))
            throw new InvalidOperationException(
                $"The model '{model.Name}' is not installed. Re-download it in Settings → Models or start a new chat.");

        if (!_runtime.IsModelLoaded || _runtime.LoadedModelId != modelId)
        {
            await _runtime.LoadModelAsync(
                model.Id, model.FullModelPath,
                model.ContextSize, model.Threads,
                model.GpuLayers, ct);
        }

        return model;
    }

    public async Task LoadModelAsync(string modelId, CancellationToken ct = default)
        => await EnsureModelLoadedAsync(modelId, ct);
}