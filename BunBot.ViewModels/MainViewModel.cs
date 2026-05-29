using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using BunBot.Services.Chat;
using BunBot.Services.Models;
using BunBot.Services.Runtime;
using BunBot.ViewModels.Base;
using System.Windows.Input;

namespace BunBot.ViewModels;

public class MainViewModel : BaseViewModel
{
    // ── Child ViewModels ──────────────────────────────────────
    public SidebarViewModel Sidebar { get; }
    public ChatViewModel Chat { get; }
    public ModelSelectorViewModel ModelSelector { get; }
    public SettingsViewModel Settings { get; }

    // ── State ─────────────────────────────────────────────────
    private bool _isSettingsOpen = false;

    public bool IsSettingsOpen
    {
        get => _isSettingsOpen;
        set => SetProperty(ref _isSettingsOpen, value);
    }

    // ── Commands ──────────────────────────────────────────────
    public ICommand OpenSettingsCommand { get; }
    public ICommand CloseSettingsCommand { get; }

    public MainViewModel(
        ChatService chatService,
        ModelRegistry modelRegistry,
        ModelDownloader modelDownloader,
        IModelRuntime runtime,
        ISettingsRepository settingsRepository)
    {
        Sidebar = new SidebarViewModel(chatService);
        Chat = new ChatViewModel(chatService, modelRegistry);
        ModelSelector = new ModelSelectorViewModel(modelRegistry, runtime);
        Settings = new SettingsViewModel(settingsRepository, modelRegistry, modelDownloader);

        // Wire sidebar → chat
        Sidebar.ChatSelected += async chat => await Chat.LoadChatAsync(chat);
        Sidebar.NewChatRequested += () => Chat.ClearChat();
        Sidebar.SettingsRequested += () => IsSettingsOpen = true;

        // Wire chat → sidebar (new chat created, title updated)
        Chat.ChatCreated += chat => Sidebar.AddChatToTop(chat);
        Chat.ChatTitleUpdated += (id, title) => Sidebar.UpdateChatTitle(id, title);

        // Wire settings close
        Settings.CloseRequested += () => IsSettingsOpen = false;
        Settings.ThemeChanged += ApplyTheme;

        OpenSettingsCommand = new AsyncRelayCommand(async _ =>
        {
            await Settings.LoadAsync();
            IsSettingsOpen = true;
        });

        CloseSettingsCommand = new RelayCommand(() => IsSettingsOpen = false);
    }

    // ── Init ──────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        await RunBusyAsync("Starting BunBot...", async () =>
        {
            await Sidebar.LoadChatsAsync();
            await ModelSelector.LoadInstalledModelsAsync();
        });
    }

    // ── Theme ─────────────────────────────────────────────────

    private void ApplyTheme(string theme)
    {
        // Called from App layer — wired via event
    }
}