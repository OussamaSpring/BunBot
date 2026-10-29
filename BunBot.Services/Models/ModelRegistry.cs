using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using System.Text.Json;

namespace BunBot.Services.Models;

public class ModelRegistry
{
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

    // Loads the downloadable catalog from a hosted JSON URL
    public async Task<IEnumerable<ModelMetadata>> FetchRemoteCatalogAsync(
        string catalogUrl, CancellationToken ct = default)
    {
        using var http = new HttpClient();
        var json = await http.GetStringAsync(catalogUrl, ct);
        var catalog = JsonSerializer.Deserialize<CatalogWrapper>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return catalog?.Models ?? Enumerable.Empty<ModelMetadata>();
    }

    private sealed class CatalogWrapper
    {
        public List<ModelMetadata> Models { get; set; } = new();
    }
}