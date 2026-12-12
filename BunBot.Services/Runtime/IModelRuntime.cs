namespace BunBot.Services.Runtime;

public interface IModelRuntime : IDisposable
{
    bool IsModelLoaded { get; }
    string? LoadedModelId { get; }

    Task LoadModelAsync(string modelId, string modelPath, int contextSize, int threads, int gpuLayers, CancellationToken ct = default);
    IAsyncEnumerable<string> InferAsync(
        IEnumerable<(string Role, string Content)> history,
        double temperature,
        int maxTokens,
        CancellationToken ct = default);

    void UnloadModel();
}
