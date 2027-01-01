using BunBot.Data.Repositories.Interfaces;
using BunBot.Services.Chat;
using BunBot.Services.Documents;
using BunBot.Services.Models;
using BunBot.Services.Runtime;
using BunBot.ViewModels.Base;
using System.Windows.Input;
using System.Windows.Threading;

namespace BunBot.ViewModels;

public class MainViewModel : BaseViewModel
{
    // -- Child ViewModels --------------------------------------
    public SidebarViewModel Sidebar { get; }
    public ChatViewModel Chat { get; }
    public ModelSelectorViewModel ModelSelector { get; }
    public SettingsViewModel Settings { get; }

    // -- States --------------------------------------

    public bool IsSettingsOpened { get; private set; }

    // -- Events --------------------------------------

    public event Action? SettingsWindowRequested;

    // -- Commands --------------------------------------
    public ICommand OpenSettingsCommand { get; }
    public ICommand OpenDownloadModelsCommand { get; }

    public MainViewModel(
        ChatService chatService,
        ModelRegistry modelRegistry,
        ModelDownloader modelDownloader,
        IModelRuntime runtime,
        ISettingsRepository settingsRepository,
        DocumentContextService documentContextService,
        SettingsViewModel settings,
        Dispatcher dispatcher)
    {
        Sidebar = new SidebarViewModel(chatService);
        Chat = new ChatViewModel(chatService, modelRegistry, documentContextService, dispatcher);
        ModelSelector = new ModelSelectorViewModel(modelRegistry, runtime);
        Settings = settings;

        // Wire sidebar → chat
        Sidebar.ChatSelected += async chat =>
        {
            if (!Chat.IsTemporaryMode && Chat.CurrentChat?.Id == chat.Id)
                return;
            await Chat.LoadChatAsync(chat);
        };
        Sidebar.NewChatRequested += () => Chat.ClearChat();


        // Wire chat → sidebar (new chat created, title updated)
        Chat.ChatCreated += chat => Sidebar.AddChatToTop(chat);
        Chat.ChatTitleUpdated += (id, title) => Sidebar.UpdateChatTitle(id, title);

        // Wire settings model changes → model selector (handles background downloads too)
        Settings.InstalledModelsChanged += async () => await ModelSelector.LoadInstalledModelsAsync();

        // When a chat is deleted from sidebar, clear active chat if it was open
        Sidebar.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SidebarViewModel.SelectedChat) &&
                Sidebar.SelectedChat == null &&
                Chat.CurrentChat != null)
            {
                Chat.ClearChat();
            }
        };


        OpenSettingsCommand = new AsyncRelayCommand(
        async _ =>
        {
            IsSettingsOpened = true;
            await Settings.LoadAsync();
            Settings.ActiveTab = SettingsTab.General;
            Settings.ModelsSubPage = ModelsSubPage.None;
            SettingsWindowRequested?.Invoke();
        },
        _ => !IsSettingsOpened
        );

        OpenDownloadModelsCommand = new AsyncRelayCommand(
        async _ =>
        {
            IsSettingsOpened = true;
            await Settings.LoadAsync();
            Settings.ActiveTab = SettingsTab.Models;
            await Settings.NavigateModelsSubPageAsync(ModelsSubPage.Download);
            SettingsWindowRequested?.Invoke();
        },
        _ => !IsSettingsOpened
        );
    }

    // -- Init -----------------------------------------------

    public async Task InitializeAsync()
    {
        await RunBusyAsync("Starting BunBot...", async () =>
        {
            await Sidebar.LoadChatsAsync();
            await ModelSelector.LoadInstalledModelsAsync();
        });
    }


    // -- Helpers -----------------------------------------------
    public void NotifySettingsClosed()
    {
        IsSettingsOpened = false;
        CommandManager.InvalidateRequerySuggested();
    }
}