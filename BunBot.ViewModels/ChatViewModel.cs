using BunBot.Models;
using BunBot.Services.Chat;
using BunBot.Services.Documents;
using BunBot.Services.Models;
using BunBot.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;

namespace BunBot.ViewModels;

public class MessageItem : ObservableObject
{
    private string _role = string.Empty;
    private string _content = string.Empty;
    private bool _isStreaming = false;

    public string Role
    {
        get => _role;
        set
        {
            if (SetProperty(ref _role, value))
                OnPropertyChanged(nameof(IsUser));
        }
    }

    public string Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }

    public bool IsUser => Role == "user";

    public bool IsStreaming
    {
        get => _isStreaming;
        set => SetProperty(ref _isStreaming, value);
    }
}

public class ChatViewModel : BaseViewModel
{
    private readonly ChatService _chatService;
    private readonly ModelRegistry _modelRegistry;
    private readonly DocumentContextService _documentContextService;
    private readonly Dispatcher _dispatcher;

    // ── State ─────────────────────────────────────────────────
    private Chat? _currentChat;
    private string _inputText = string.Empty;
    private bool _isTemporaryMode = false;
    private bool _isInferring = false;
    private MessageItem? _streamingMessage;
    private CancellationTokenSource? _inferenceCts;

    // Temporary chat in-memory history
    private readonly List<(string Role, string Content)> _tempHistory = new();

    public Chat? CurrentChat
    {
        get => _currentChat;
        set => SetProperty(ref _currentChat, value);
    }

    public string InputText
    {
        get => _inputText;
        set
        {
            SetProperty(ref _inputText, value);
            OnPropertyChanged(nameof(CanSend));
        }
    }

    public bool IsTemporaryMode
    {
        get => _isTemporaryMode;
        set => SetProperty(ref _isTemporaryMode, value);
    }

    public bool IsInferring
    {
        get => _isInferring;
        set
        {
            SetProperty(ref _isInferring, value);
            OnPropertyChanged(nameof(CanSend));
        }
    }

    public bool IsNewChat => CurrentChat == null && !IsTemporaryMode;
    public bool CanSend => !string.IsNullOrWhiteSpace(InputText) && !IsInferring;

    public ObservableCollection<MessageItem> Messages { get; } = new();
    public ObservableCollection<string> PendingAttachments { get; } = new();

    // ── Events ────────────────────────────────────────────────
    public event Action<string, string>? ChatTitleUpdated; // chatId, newTitle
    public event Action<Chat>? ChatCreated;
    public event Action<string>? NotificationRequested;
    public event Action? AttachFileRequested;

    // ── Commands ──────────────────────────────────────────────
    public ICommand SendCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RegenerateCommand { get; }
    public ICommand ToggleTemporaryCommand { get; }
    public ICommand DeleteCurrentChatCommand { get; }
    public ICommand AttachFileCommand { get; }
    public ICommand RemoveAttachmentCommand { get; }

    public ChatViewModel(
        ChatService chatService,
        ModelRegistry modelRegistry,
        DocumentContextService documentContextService,
        Dispatcher dispatcher)
    {
        _chatService = chatService;
        _modelRegistry = modelRegistry;
        _documentContextService = documentContextService;
        _dispatcher = dispatcher;

        _chatService.TokenReceived += OnTokenReceived;
        _chatService.InferenceCompleted += OnInferenceCompleted;
        _chatService.InferenceError += OnInferenceError;

        SendCommand = new AsyncRelayCommand(
            async _ => await SendAsync(),
            _ => CanSend);

        CancelCommand = new RelayCommand(
            () => _inferenceCts?.Cancel(),
            () => IsInferring);

        RegenerateCommand = new AsyncRelayCommand(
            async _ => await RegenerateAsync(),
            _ => !IsInferring && Messages.Any(m => m.Role == "assistant"));

        ToggleTemporaryCommand = new RelayCommand(() =>
        {
            IsTemporaryMode = !IsTemporaryMode;
            ClearChat();
        });

        DeleteCurrentChatCommand = new AsyncRelayCommand(async _ =>
        {
            if (CurrentChat != null)
                await _chatService.DeleteChatAsync(CurrentChat.Id);
        });

        AttachFileCommand = new RelayCommand(() => AttachFileRequested?.Invoke());

        RemoveAttachmentCommand = new RelayCommand(p =>
        {
            if (p is string path)
                PendingAttachments.Remove(path);
        });
    }

    // ── Load existing chat ────────────────────────────────────

    public async Task LoadChatAsync(Chat chat)
    {
        if (IsInferring && CurrentChat?.Id == chat.Id)
            return;

        CurrentChat = chat;
        IsTemporaryMode = false;
        Messages.Clear();

        var messages = await _chatService.GetMessagesAsync(chat.Id);
        foreach (var msg in messages)
        {
            Messages.Add(new MessageItem
            {
                Role = msg.Role,
                Content = msg.Content
            });
        }

        OnPropertyChanged(nameof(IsNewChat));
        CommandManager.InvalidateRequerySuggested();
    }

    public void ClearChat()
    {
        CurrentChat = null;
        Messages.Clear();
        PendingAttachments.Clear();
        _tempHistory.Clear();
        InputText = string.Empty;
        OnPropertyChanged(nameof(IsNewChat));
        CommandManager.InvalidateRequerySuggested();
    }

    public void AddAttachments(IEnumerable<string> filePaths)
    {
        foreach (var path in filePaths)
        {
            if (!string.IsNullOrWhiteSpace(path) && !PendingAttachments.Contains(path))
                PendingAttachments.Add(path);
        }
    }

    // ── Send ──────────────────────────────────────────────────

    private async Task SendAsync()
    {
        var text = InputText.Trim();
        if (string.IsNullOrEmpty(text)) return;

        var attachments = PendingAttachments.ToList();
        PendingAttachments.Clear();
        InputText = string.Empty;
        _inferenceCts = new CancellationTokenSource();

        // Add user bubble immediately
        Messages.Add(new MessageItem { Role = "user", Content = text });

        // Add empty streaming assistant bubble
        _streamingMessage = new MessageItem
        {
            Role = "assistant",
            Content = string.Empty,
            IsStreaming = true
        };
        Messages.Add(_streamingMessage);

        IsInferring = true;

        try
        {
            if (IsTemporaryMode)
            {
                await SendTemporaryAsync(text, attachments);
            }
            else
            {
                await SendPersistentAsync(text, attachments);
            }
        }
        finally
        {
            _inferenceCts.Dispose();
            _inferenceCts = null;
        }
    }

    private async Task SendPersistentAsync(string text, IReadOnlyList<string> attachments)
    {
        try
        {
            // Create chat on first message (after verifying the model loads cleanly)
            if (CurrentChat == null)
            {
                var activeModel = await _modelRegistry.GetActiveModelAsync()
                    ?? throw new InvalidOperationException("No model selected.");

                await _chatService.LoadModelAsync(activeModel.Id, _inferenceCts!.Token);

                var chat = await _chatService.CreateChatAsync(activeModel.Id);
                CurrentChat = chat;
                ChatCreated?.Invoke(chat);
                OnPropertyChanged(nameof(IsNewChat));
            }

            var model = await _modelRegistry.GetModelByIdAsync(CurrentChat.ModelId)
                ?? throw new InvalidOperationException("Bound model metadata not found.");

            var attachmentContext = await ExtractAttachmentContextAsync(attachments, model.ContextSize);

            await _chatService.SendMessageAsync(
                CurrentChat.Id, text,
                model.Temperature, model.MaxTokens,
                attachmentContext,
                _inferenceCts!.Token);
        }
        catch (OperationCanceledException)
        {
            if (_streamingMessage != null && string.IsNullOrEmpty(_streamingMessage.Content))
                _streamingMessage.Content = "Generation cancelled.";
            OnInferenceCompleted();
        }
        catch (Exception ex)
        {
            OnInferenceError(ex.Message);
        }
    }

    private async Task SendTemporaryAsync(string text, IReadOnlyList<string> attachments)
    {
        try
        {
            var activeModel = await _modelRegistry.GetActiveModelAsync()
                ?? throw new InvalidOperationException("No model selected.");

            var attachmentContext = await ExtractAttachmentContextAsync(attachments, activeModel.ContextSize);

            await foreach (var token in _chatService.SendTemporaryMessageAsync(
                _tempHistory, text,
                activeModel.Temperature, activeModel.MaxTokens,
                attachmentContext,
                _inferenceCts!.Token))
            {
                OnTokenReceived(token);
            }

            // Save assistant response to temp history
            _tempHistory.Add(("assistant", _streamingMessage?.Content ?? string.Empty));
            OnInferenceCompleted();
        }
        catch (OperationCanceledException)
        {
            // Keep partial response in temporary history
            _tempHistory.Add(("assistant", _streamingMessage?.Content ?? string.Empty));
            OnInferenceCompleted();
        }
        catch (Exception ex)
        {
            OnInferenceError(ex.Message);
        }
    }

    private async Task RegenerateAsync()
    {
        if (IsInferring || Messages.Count == 0) return;

        var lastAssistant = Messages.LastOrDefault(m => m.Role == "assistant");
        if (lastAssistant == null) return;

        lastAssistant.Content = string.Empty;
        lastAssistant.IsStreaming = true;
        _streamingMessage = lastAssistant;
        _inferenceCts = new CancellationTokenSource();
        IsInferring = true;

        try
        {
            if (IsTemporaryMode)
            {
                var activeModel = await _modelRegistry.GetActiveModelAsync()
                    ?? throw new InvalidOperationException("No model selected.");

                await foreach (var token in _chatService.RegenerateTemporaryMessageAsync(
                    _tempHistory, activeModel.Temperature, activeModel.MaxTokens, _inferenceCts.Token))
                {
                    OnTokenReceived(token);
                }

                _tempHistory.Add(("assistant", _streamingMessage.Content));
                OnInferenceCompleted();
            }
            else if (CurrentChat != null)
            {
                var model = await _modelRegistry.GetModelByIdAsync(CurrentChat.ModelId)
                    ?? throw new InvalidOperationException("Bound model metadata not found.");

                await _chatService.RegenerateLastResponseAsync(
                    CurrentChat.Id, model.Temperature, model.MaxTokens, _inferenceCts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            if (IsTemporaryMode)
                _tempHistory.Add(("assistant", _streamingMessage?.Content ?? string.Empty));
            OnInferenceCompleted();
        }
        catch (Exception ex)
        {
            OnInferenceError(ex.Message);
        }
        finally
        {
            _inferenceCts.Dispose();
            _inferenceCts = null;
        }
    }

    private async Task<string?> ExtractAttachmentContextAsync(IReadOnlyList<string> attachments, int contextSize)
    {
        if (attachments.Count == 0)
            return null;

        var result = await _documentContextService.BuildContextAsync(attachments, contextSize, _inferenceCts!.Token);
        foreach (var warning in result.Warnings)
            NotificationRequested?.Invoke(warning);

        return string.IsNullOrWhiteSpace(result.FormattedContext) ? null : result.FormattedContext;
    }

    // ── Streaming callbacks ───────────────────────────────────

    private void OnTokenReceived(string token)
    {
        _dispatcher.Invoke(() =>
        {
            if (_streamingMessage != null)
                _streamingMessage.Content += token;
        });
    }

    private void OnInferenceCompleted()
    {
        _dispatcher.Invoke(() =>
        {
            if (_streamingMessage != null)
                _streamingMessage.IsStreaming = false;

            IsInferring = false;
            _streamingMessage = null;
            CommandManager.InvalidateRequerySuggested();

            if (CurrentChat != null && Messages.Count == 2)
            {
                var firstUser = Messages.FirstOrDefault(m => m.IsUser)?.Content ?? string.Empty;
                var autoTitle = firstUser.Length > 40 ? firstUser[..40] + "..." : firstUser;
                CurrentChat.Title = autoTitle;
                ChatTitleUpdated?.Invoke(CurrentChat.Id, CurrentChat.Title);
            }
        });
    }

    private void OnInferenceError(string error)
    {
        _dispatcher.Invoke(() =>
        {
            if (_streamingMessage != null)
            {
                _streamingMessage.Content = $"Error: {error}";
                _streamingMessage.IsStreaming = false;
            }

            IsInferring = false;
            _streamingMessage = null;
            CommandManager.InvalidateRequerySuggested();
        });
    }
}