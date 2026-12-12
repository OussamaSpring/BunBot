using BunBot.Models;
using BunBot.Services.Models;
using BunBot.Services.Runtime;
using BunBot.ViewModels.Base;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace BunBot.ViewModels;

public class ModelSelectorViewModel : BaseViewModel
{
    private readonly ModelRegistry _registry;
    private readonly IModelRuntime _runtime;

    private ModelMetadata? _activeModel;

    public ModelMetadata? ActiveModel
    {
        get => _activeModel;
        set => SetProperty(ref _activeModel, value);
    }

    public ObservableCollection<ModelMetadata> InstalledModels { get; } = new();

    public ICommand SelectModelCommand { get; }

    public ModelSelectorViewModel(ModelRegistry registry, IModelRuntime runtime)
    {
        _registry = registry;
        _runtime = runtime;

        SelectModelCommand = new AsyncRelayCommand(async p =>
        {
            if (p is ModelMetadata model)
                await SelectModelAsync(model);
        });
    }

    public async Task LoadInstalledModelsAsync()
    {
        var models = await _registry.GetInstalledModelsAsync();
        InstalledModels.Clear();
        foreach (var model in models)
            InstalledModels.Add(model);

        var savedActive = await _registry.GetActiveModelAsync();
        var active = savedActive != null
            ? InstalledModels.FirstOrDefault(m => m.Id == savedActive.Id)
            : null;

        if (active == null && InstalledModels.Count > 0)
        {
            active = InstalledModels[0];
            await _registry.SetActiveModelAsync(active.Id);
        }

        ActiveModel = active;
    }

    private async Task SelectModelAsync(ModelMetadata model)
    {
        if (ActiveModel?.Id == model.Id) return;

        await RunBusyAsync("Loading model...", async () =>
        {
            _runtime.UnloadModel();
            await _registry.SetActiveModelAsync(model.Id);

            // Load is handled lazily on first inference in ChatService
            ActiveModel = model;
        });
    }
}