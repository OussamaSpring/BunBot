using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using BunBot.Services.Models;
using BunBot.ViewModels.Base;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;

namespace BunBot.ViewModels;

public enum SettingsTab { General, Models, Data, About }
public enum ModelsSubPage { None, Installed, Download }

public class SettingsViewModel : BaseViewModel
{
    private readonly ISettingsRepository _settingsRepository;
    private readonly ModelRegistry _modelRegistry;
    private readonly ModelDownloader _modelDownloader;


    #region State Properties

    private SettingsTab _activeTab = SettingsTab.General;
    private ModelsSubPage _modelsSubPage = ModelsSubPage.None;
    private string _selectedTheme = "System";
    private string _downloadSearchQuery = string.Empty;
    private string _modelsDirectory = string.Empty;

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

    public string ModelsDirectory
    {
        get => _modelsDirectory;
        set => SetProperty(ref _modelsDirectory, value);
    }

    public ObservableCollection<ModelMetadata> InstalledModels { get; } = new();
    public ObservableCollection<ModelMetadata> RemoteModels { get; } = new();
    public ObservableCollection<ModelMetadata> FilteredRemoteModels { get; } = new();
    public ObservableCollection<ModelCardViewModel> InstalledModelCards { get; } = new();
    public ObservableCollection<ModelCardViewModel> RemoteModelCards { get; } = new();

    private readonly Dictionary<string, CancellationTokenSource> _activeDownloads = new();
    private readonly Dictionary<string, (string Name, double Progress, string StatusText)> _activeDownloadStates = new();

    public bool HasActiveDownloads => _activeDownloads.Count > 0;

    public string ActiveDownloadSummary
    {
        get
        {
            if (_activeDownloadStates.Count == 0)
                return string.Empty;

            var first = _activeDownloadStates.Values.First();
            var suffix = _activeDownloadStates.Count > 1 ? $" (+{_activeDownloadStates.Count - 1} more)" : string.Empty;
            return $"Downloading {first.Name} • {first.StatusText}{suffix}";
        }
    }

    #endregion

    #region Events

    public event Action? CloseRequested;
    public event Action<string>? ThemeChanged;
    public event Action? ExportDataRequested;
    public event Action? ImportDataRequested;
    public event Action? DeleteAllChatsRequested;
    public event Action<ModelMetadata>? DeleteModelRequested;
    public event Action<ModelMetadata>? DownloadModelRequested;
    public event Action? ChangeModelsDirectoryRequested;
    public event Action? InstalledModelsChanged;

    #endregion

    #region Commands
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
    public ICommand ChangeModelsDirectoryCommand { get; }

    #endregion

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
        ChangeModelsDirectoryCommand = new RelayCommand(() => ChangeModelsDirectoryRequested?.Invoke());
    }

    // ── Init ──────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        var theme = await _settingsRepository.GetValueAsync("Theme");
        _selectedTheme = theme ?? "System";
        OnPropertyChanged(nameof(SelectedTheme));

        var dir = await _settingsRepository.GetValueAsync("ModelsDirectory");
        if (string.IsNullOrWhiteSpace(dir))
        {
            dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "BunBot", "Models");
        }
        ModelsDirectory = dir;
    }

    public async Task SetModelsDirectoryAsync(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
            return;

        Directory.CreateDirectory(directoryPath);
        await _settingsRepository.SetValueAsync("ModelsDirectory", directoryPath);
        ModelsDirectory = directoryPath;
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
        InstalledModelCards.Clear();
        foreach (var m in models)
        {
            InstalledModels.Add(m);
            InstalledModelCards.Add(CreateCard(m, isInstalled: true));
        }
    }

    private async Task LoadRemoteModelsAsync()
    {
        await RunBusyAsync("Fetching catalog...", async () =>
        {
            const string catalogUrl = "https://raw.githubusercontent.com/OussamaSpring/BunBot/main/bunbot-catalog.json";
            try
            {
                var installedIds = (await _modelRegistry.GetInstalledModelsAsync())
                    .Select(m => m.Id)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var models = await _modelRegistry.FetchRemoteCatalogAsync(catalogUrl);
                RemoteModels.Clear();
                FilteredRemoteModels.Clear();
                RemoteModelCards.Clear();
                foreach (var m in models)
                {
                    RemoteModels.Add(m);
                    FilteredRemoteModels.Add(m);
                    RemoteModelCards.Add(CreateCard(m, isInstalled: false, isAlreadyDownloaded: installedIds.Contains(m.Id)));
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
        var card = InstalledModelCards.FirstOrDefault(c => c.Model?.Id == model.Id);
        if (card != null)
            InstalledModelCards.Remove(card);
        var remoteCard = RemoteModelCards.FirstOrDefault(c => c.Model?.Id == model.Id);
        if (remoteCard != null)
            remoteCard.IsAlreadyDownloaded = false;
        InstalledModelsChanged?.Invoke();
    }

    public async Task DownloadModelAsync(ModelMetadata model)
    {
        if (string.IsNullOrWhiteSpace(model.DownloadUrl) || _activeDownloads.ContainsKey(model.Id))
            return;

        if (await _modelRegistry.GetModelByIdAsync(model.Id) is { IsDownloaded: true })
            return;

        var cts = new CancellationTokenSource();
        _activeDownloads[model.Id] = cts;
        _activeDownloadStates[model.Id] = (model.Name, 0, "Starting download...");
        NotifyDownloadStateChanged();

        var initialCard = RemoteModelCards.FirstOrDefault(c => c.Model?.Id == model.Id);
        if (initialCard != null)
        {
            initialCard.IsDownloading = true;
            initialCard.DownloadProgress = 0;
            initialCard.DownloadStatusText = "Starting download...";
        }

        var progress = new Progress<ModelDownloadProgress>(p =>
        {
            var statusText = FormatDownloadStatus(p);
            _activeDownloadStates[model.Id] = (model.Name, p.Percentage, statusText);
            OnPropertyChanged(nameof(ActiveDownloadSummary));

            var liveCard = RemoteModelCards.FirstOrDefault(c => c.Model?.Id == model.Id);
            if (liveCard != null)
            {
                liveCard.IsDownloading = true;
                liveCard.DownloadProgress = p.Percentage;
                liveCard.DownloadStatusText = statusText;
            }
        });

        try
        {
            await _modelDownloader.DownloadModelAsync(model, model.DownloadUrl, progress, cts.Token);
            if (await _modelRegistry.GetActiveModelAsync() == null)
                await _modelRegistry.SetActiveModelAsync(model.Id);
            await LoadInstalledModelsAsync();
            var completedCard = RemoteModelCards.FirstOrDefault(c => c.Model?.Id == model.Id);
            if (completedCard != null)
                completedCard.IsAlreadyDownloaded = true;
            InstalledModelsChanged?.Invoke();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Partial file cleaned up by ModelDownloader
        }
        catch (Exception ex)
        {
            var liveCard = RemoteModelCards.FirstOrDefault(c => c.Model?.Id == model.Id);
            if (liveCard != null)
                liveCard.DownloadStatusText = $"Failed: {ex.Message}";
        }
        finally
        {
            _activeDownloads.Remove(model.Id);
            _activeDownloadStates.Remove(model.Id);
            cts.Dispose();
            NotifyDownloadStateChanged();

            var liveCard = RemoteModelCards.FirstOrDefault(c => c.Model?.Id == model.Id);
            if (liveCard != null)
            {
                liveCard.IsDownloading = false;
                liveCard.DownloadProgress = 0;
                liveCard.DownloadStatusText = string.Empty;
            }
        }
    }

    public void CancelAllDownloads()
    {
        foreach (var cts in _activeDownloads.Values.ToList())
            cts.Cancel();
    }

    private void NotifyDownloadStateChanged()
    {
        OnPropertyChanged(nameof(HasActiveDownloads));
        OnPropertyChanged(nameof(ActiveDownloadSummary));
    }

    private static string FormatDownloadStatus(ModelDownloadProgress p)
    {
        static string FormatBytes(long bytes) => bytes >= 1024L * 1024 * 1024
            ? $"{bytes / (1024.0 * 1024.0 * 1024.0):0.00} GB"
            : $"{bytes / (1024.0 * 1024.0):0.0} MB";

        static string FormatEta(TimeSpan eta)
        {
            if (eta.TotalHours >= 1)
                return $"~{(int)eta.TotalHours}h {eta.Minutes}m left";
            if (eta.TotalMinutes >= 1)
                return $"~{eta.Minutes}m {eta.Seconds}s left";
            return $"~{Math.Max(1, eta.Seconds)}s left";
        }

        var speedMb = p.BytesPerSecond / (1024.0 * 1024.0);
        var downloaded = FormatBytes(p.BytesDownloaded);
        var total = p.TotalBytes > 0 ? $" / {FormatBytes(p.TotalBytes)}" : string.Empty;
        var etaPart = p.EstimatedRemaining is { } eta && p.Percentage < 100
            ? $" • {FormatEta(eta)}"
            : string.Empty;

        return $"{p.Percentage:0}% • {downloaded}{total} • {speedMb:0.0} MB/s{etaPart}";
    }

    private void CancelDownload(string modelId)
    {
        if (_activeDownloads.TryGetValue(modelId, out var cts))
            cts.Cancel();
    }

    private ModelCardViewModel CreateCard(ModelMetadata model, bool isInstalled, bool isAlreadyDownloaded = false)
    {
        var card = new ModelCardViewModel
        {
            Model = model,
            Name = model.Name,
            Size = string.IsNullOrWhiteSpace(model.ParameterSize) ? "GGUF" : model.ParameterSize,
            Description = model.Description,
            Rating = string.IsNullOrWhiteSpace(model.Rating) ? "—" : model.Rating,
            FileSize = model.SizeBytes > 0 ? model.FormattedSize : string.Empty,
            IsAlreadyDownloaded = isAlreadyDownloaded,
            DeleteCommand = isInstalled ? new RelayCommand(() => DeleteModelRequested?.Invoke(model)) : null,
            CancelDownloadCommand = !isInstalled ? new RelayCommand(() => CancelDownload(model.Id)) : null
        };

        if (!isInstalled)
        {
            card.DownloadCommand = new RelayCommand(
                () => DownloadModelRequested?.Invoke(model),
                () => !card.IsAlreadyDownloaded);
        }

        if (!isInstalled && _activeDownloadStates.TryGetValue(model.Id, out var state))
        {
            card.IsDownloading = true;
            card.DownloadProgress = state.Progress;
            card.DownloadStatusText = state.StatusText;
        }

        return card;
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