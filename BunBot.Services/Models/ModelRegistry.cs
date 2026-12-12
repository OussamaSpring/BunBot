using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using System.Reflection;
using System.Text.Json;

namespace BunBot.Services.Models;

public class ModelRegistry
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IModelRepository _modelRepository;
    private readonly ISettingsRepository _settingsRepository;

    public ModelRegistry(IModelRepository modelRepository,
        ISettingsRepository settingsRepository)
    {
        _modelRepository = modelRepository;
        _settingsRepository = settingsRepository;
    }

    public async Task<IEnumerable<ModelMetadata>> GetAllModelsAsync()
        => await _modelRepository.GetAllAsync();

    public async Task<ModelMetadata?> GetModelByIdAsync(string id)
        => await _modelRepository.GetByIdAsync(id);

    public async Task<ModelMetadata?> GetActiveModelAsync()
    {
        var activeId = await _settingsRepository.GetValueAsync("ActiveModelId");

        if (string.IsNullOrWhiteSpace(activeId))
            return null;

        return await _modelRepository.GetByIdAsync(activeId);
    }

    public async Task SetActiveModelAsync(string modelId)
        => await _settingsRepository.SetValueAsync("ActiveModelId", modelId);

    public async Task RegisterModelAsync(ModelMetadata model)
    {
        var existing = await _modelRepository.GetByIdAsync(model.Id);
        if (existing != null)
            await _modelRepository.UpdateAsync(model);
        else
            await _modelRepository.AddAsync(model);
    }

    public async Task UnregisterModelAsync(string modelId)
    {
        // If this was the active model, clear active
        var activeId = await _settingsRepository.GetValueAsync("ActiveModelId");
        if (activeId == modelId)
            await _settingsRepository.SetValueAsync("ActiveModelId", string.Empty);

        await _modelRepository.DeleteAsync(modelId);
    }

    public async Task<IEnumerable<ModelMetadata>> GetInstalledModelsAsync()
    {
        var all = await _modelRepository.GetAllAsync();
        return all.Where(m => m.IsDownloaded);
    }

    // Loads the downloadable catalog from a hosted JSON URL, falling back to the embedded catalog
    public async Task<IEnumerable<ModelMetadata>> FetchRemoteCatalogAsync(
        string? catalogUrl, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(catalogUrl) &&
            !catalogUrl.Contains("your-cdn.com", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
                var json = await http.GetStringAsync(catalogUrl, ct);
                var catalog = JsonSerializer.Deserialize<CatalogWrapper>(json, JsonOptions);
                if (catalog?.Models is { Count: > 0 })
                    return catalog.Models;
            }
            catch when (!ct.IsCancellationRequested)
            {
                // Fall back to embedded catalog when offline or unreachable
            }
        }

        return GetEmbeddedCatalog();
    }

    public IEnumerable<ModelMetadata> GetEmbeddedCatalog()
    {
        var assembly = Assembly.GetExecutingAssembly();
        const string resourceName = "BunBot.Services.Catalog.default-catalog.json";
        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
            return Enumerable.Empty<ModelMetadata>();

        var catalog = JsonSerializer.Deserialize<CatalogWrapper>(stream, JsonOptions);
        return catalog?.Models ?? Enumerable.Empty<ModelMetadata>();
    }

    private sealed class CatalogWrapper
    {
        public int SchemaVersion { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<ModelMetadata> Models { get; set; } = new();
    }
}