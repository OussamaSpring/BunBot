using BunBot.Models;
using BunBot.Services.Chat;
using BunBot.ViewModels.Base;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace BunBot.ViewModels;

public class SidebarViewModel : BaseViewModel
{
    private readonly ChatService _chatService;

    // ── State ─────────────────────────────────────────────────
    private bool _isExpanded = true;
    private string _searchQuery = string.Empty;
    private Chat? _selectedChat;

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            SetProperty(ref _searchQuery, value);
            _ = SearchChatsAsync(value);
        }
    }

    public Chat? SelectedChat
    {
        get => _selectedChat;
        set
        {
            SetProperty(ref _selectedChat, value);
            if (value != null)
                ChatSelected?.Invoke(value);
        }
    }

    public ObservableCollection<Chat> Chats { get; } = new();

    // ── Events ────────────────────────────────────────────────
    public event Action<Chat>? ChatSelected;
    public event Action? NewChatRequested;

    // ── Commands ──────────────────────────────────────────────
    public ICommand ToggleSidebarCommand { get; }
    public ICommand NewChatCommand { get; }
    public ICommand SelectChatCommand { get; }
    public ICommand RenameChatCommand { get; }
    public ICommand DeleteChatCommand { get; }

    public SidebarViewModel(ChatService chatService)
    {
        _chatService = chatService;

        ToggleSidebarCommand = new RelayCommand(() => IsExpanded = !IsExpanded);
        NewChatCommand = new RelayCommand(() =>
        {
            SelectedChat = null;
            NewChatRequested?.Invoke();
        });

        SelectChatCommand = new RelayCommand(p =>
        {
            if (p is Chat chat) SelectedChat = chat;
        });

        RenameChatCommand = new AsyncRelayCommand(async p =>
        {
            if (p is (string id, string newTitle))
                await RenameChatAsync(id, newTitle);
        });

        DeleteChatCommand = new AsyncRelayCommand(async p =>
        {
            if (p is string id)
                await DeleteChatAsync(id);
        });
    }

    // ── Methods ───────────────────────────────────────────────

    public async Task LoadChatsAsync()
    {
        var chats = await _chatService.GetAllChatsAsync();
        Chats.Clear();
        foreach (var chat in chats)
            Chats.Add(chat);
    }

    private async Task SearchChatsAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            await LoadChatsAsync();
            return;
        }

        var results = await _chatService.SearchChatsAsync(query);
        Chats.Clear();
        foreach (var chat in results)
            Chats.Add(chat);
    }

    private async Task RenameChatAsync(string chatId, string newTitle)
    {
        await _chatService.RenameChatAsync(chatId, newTitle);
        var chat = Chats.FirstOrDefault(c => c.Id == chatId);
        if (chat != null) chat.Title = newTitle;
    }

    private async Task DeleteChatAsync(string chatId)
    {
        await _chatService.DeleteChatAsync(chatId);
        var chat = Chats.FirstOrDefault(c => c.Id == chatId);
        if (chat != null) Chats.Remove(chat);

        if (SelectedChat?.Id == chatId)
            SelectedChat = null;
    }

    public void AddChatToTop(Chat chat)
    {
        Chats.Insert(0, chat);
        // Update selection highlight without triggering ChatSelected (which would reload and clear active messages)
        SetProperty(ref _selectedChat, chat, nameof(SelectedChat));
    }

    public void UpdateChatTitle(string chatId, string title)
    {
        var chat = Chats.FirstOrDefault(c => c.Id == chatId);
        if (chat != null) chat.Title = title;
    }
}