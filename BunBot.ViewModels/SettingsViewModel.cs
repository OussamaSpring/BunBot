using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using BunBot.Services.Models;
using BunBot.ViewModels.Base;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace BunBot.ViewModels;

public enum SettingsTab { General, Models, Data, About }
public enum ModelsSubPage { None, Installed, Download }

public class SettingsViewModel : BaseViewModel
{
    private readonly ISettingsRepository _settingsRepository;
    private readonly ModelRegistry _modelRegistry;
    private readonly ModelDownloader _modelDownloader;

    // ── State ─────────────────────────────────────────────────
    private SettingsTab _activeTab = SettingsTab.General;
    private ModelsSubPage _modelsSubPage = ModelsSubPage.None;
    private string _selectedTheme = "System";
    private string _downloadSearchQuery = string.Empty;

    public SettingsTab ActiveTab
    {
        get => _activeTab;
        set => SetProperty(ref _activeTab, value);
    }

    public ModelsSubPage ModelsSubPage
    {
        get => _modelsSubPage;
        set => SetProperty(ref _modelsSubPage, value);
    }

    public string SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            SetProperty(ref _selectedTheme, value);
            _ = SaveThemeAsync(value);
        }
    }

    public string DownloadSearchQuery
    {
        get => _downloadSearchQuery;
        set
        {
            SetProperty(ref _downloadSearchQuery, value);
            FilterRemoteModels(value);
        }
    }

    public ObservableCollection<ModelMetadata> InstalledModels { get; } = new();
    public ObservableCollection<ModelMetadata> RemoteModels { get; } = new();
    public ObservableCollection<ModelMetadata> FilteredRemoteModels { get; } = new();

    // ── Events ────────────────────────────────────────────────
    public event Action? CloseRequested;
    public event Action<string>? ThemeChanged;
    public event Action? DeleteAllChatsRequested;
    public event Action? ExportDataRequested;
    public event Action? ImportDataRequested;
    public event Action<ModelMetadata>? DeleteModelRequested;
    public event Action<ModelMetadata>? DownloadModelRequested;

    // ── Commands ──────────────────────────────────────────────
    public ICommand NavigateTabCommand { get; }
    public ICommand NavigateModelsSubPageCommand { get; }
    public ICommand BackFromSubPageCommand { get; }
    public ICommand CloseCommand { get; }
    public ICommand SelectThemeCommand { get; }
    public ICommand DeleteInstalledModelCommand { get; }
    public ICommand DownloadModelCommand { get; }
    public ICommand ExportDataCommand { get; }
    public ICommand ImportDataCommand { get; }
    public ICommand DeleteAllChatsCommand { get; }

    public SettingsViewModel(ISettingsRepository settingsRepository,
        ModelRegistry modelRegistry, ModelDownloader modelDownloader)
    {
        _settingsRepository = settingsRepository;
        _modelRegistry = modelRegistry;
        _modelDownloader = modelDownloader;

        NavigateTabCommand = new RelayCommand(p =>
        {
            if (p is SettingsTab tab) ActiveTab = tab;
        });

        NavigateModelsSubPageCommand = new AsyncRelayCommand(async p =>
        {
            if (p is ModelsSubPage page)
                await NavigateModelsSubPageAsync(page);
        });

        BackFromSubPageCommand = new RelayCommand(() =>
            ModelsSubPage = ModelsSubPage.None);

        CloseCommand = new RelayCommand(() => CloseRequested?.Invoke());

        SelectThemeCommand = new RelayCommand(p =>
        {
            if (p is string theme) SelectedTheme = theme;
        });

        DeleteInstalledModelCommand = new RelayCommand(p =>
        {
            if (p is ModelMetadata model) DeleteModelRequested?.Invoke(model);
        });

        DownloadModelCommand = new RelayCommand(p =>
        {
            if (p is ModelMetadata model) DownloadModelRequested?.Invoke(model);
        });

        ExportDataCommand = new RelayCommand(() => ExportDataRequested?.Invoke());
        ImportDataCommand = new RelayCommand(() => ImportDataRequested?.Invoke());
        DeleteAllChatsCommand = new RelayCommand(() => DeleteAllChatsRequested?.Invoke());
    }

    // ── Init ──────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        var theme = await _settingsRepository.GetValueAsync("Theme");
        _selectedTheme = theme ?? "System";
        OnPropertyChanged(nameof(SelectedTheme));
    }

    // ── Navigation ────────────────────────────────────────────

    private async Task NavigateModelsSubPageAsync(ModelsSubPage page)
    {
        ModelsSubPage = page;

        if (page == ModelsSubPage.Installed)
            await LoadInstalledModelsAsync();
        else if (page == ModelsSubPage.Download)
            await LoadRemoteModelsAsync();
    }

    // ── Models ────────────────────────────────────────────────

    private async Task LoadInstalledModelsAsync()
    {
        var models = await _modelRegistry.GetInstalledModelsAsync();
        InstalledModels.Clear();
        foreach (var m in models) InstalledModels.Add(m);
    }

    private async Task LoadRemoteModelsAsync()
    {
        await RunBusyAsync("Fetching catalog...", async () =>
        {
            // Replace with your hosted catalog URL
            const string catalogUrl = "https://your-cdn.com/bunbot-catalog.json";
            try
            {
                var models = await _modelRegistry.FetchRemoteCatalogAsync(catalogUrl);
                RemoteModels.Clear();
                FilteredRemoteModels.Clear();
                foreach (var m in models)
                {
                    RemoteModels.Add(m);
                    FilteredRemoteModels.Add(m);
                }
            }
            catch
            {
                // Catalog unavailable — show empty state in UI
            }
        });
    }

    public async Task ConfirmDeleteModelAsync(ModelMetadata model)
    {
        await _modelDownloader.DeleteModelAsync(model.Id);
        InstalledModels.Remove(model);
    }

    private void FilterRemoteModels(string query)
    {
        FilteredRemoteModels.Clear();
        var results = string.IsNullOrWhiteSpace(query)
            ? RemoteModels
            : RemoteModels.Where(m =>
                m.Name.Contains(query, StringComparison.OrdinalIgnoreCase));

        foreach (var m in results)
            FilteredRemoteModels.Add(m);
    }

    // ── Settings ──────────────────────────────────────────────

    private async Task SaveThemeAsync(string theme)
    {
        await _settingsRepository.SetValueAsync("Theme", theme);
        ThemeChanged?.Invoke(theme);
    }
}