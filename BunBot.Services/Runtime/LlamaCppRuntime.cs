using BunBot.Services.Runtime;
using LLama;
using LLama.Common;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace BunBot.Services;

public class LlamaCppRuntime : IModelRuntime
{
    private LLamaWeights? _weights;
    private LLamaContext? _context;
    private ModelParams? _modelParams;

    public bool IsModelLoaded => _weights != null;
    public string? LoadedModelId { get; private set; }

    public Task LoadModelAsync(string modelId, string modelPath, int contextSize, int threads, int gpuLayers, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            UnloadModel();

            _modelParams = new ModelParams(modelPath)
            {
                ContextSize = (uint)contextSize,
                Threads = threads,
                GpuLayerCount = gpuLayers,
            };

            _weights = LLamaWeights.LoadFromFile(_modelParams);
            _context = _weights.CreateContext(_modelParams);
            LoadedModelId = modelId;

        }, ct);
    }

    public async IAsyncEnumerable<string> InferAsync(IEnumerable<(string Role, string Content)> history, double temperature, int maxTokens,[EnumeratorCancellation] CancellationToken ct = default)
    {
        if (_weights == null || _context == null)
            throw new InvalidOperationException("No model loaded");

        var executor = new InteractiveExecutor(_context);
        var session = new ChatSession(executor);

        // Build the prompt from history
        var messages = history.Select(h => new ChatHistory.Message(
            h.Role == "user" ? AuthorRole.User : AuthorRole.Assistant,
            h.Content
            )).ToList();

        session.History.Messages.AddRange(messages);

        var inferParams = new InferenceParams
        {
            //Temperature = (float)temperature,
            MaxTokens = maxTokens,
            AntiPrompts = new List<string> { "User:", "\nUser:" }
        };

        // Get the last user message as the prompt
        var lastUserMessage = history.LastOrDefault(h => h.Role == "user").Content ?? string.Empty;

        await foreach(var token in session.ChatAsync(
            new ChatHistory.Message(AuthorRole.User, lastUserMessage), inferParams, ct))
        {
            if (ct.IsCancellationRequested)
                yield break;

            yield return token;
        }
    }

    public void UnloadModel()
    {
        _context?.Dispose();
        _weights?.Dispose();
        _context = null;
        _weights = null;
        LoadedModelId = null;
    }

    public void Dispose() => UnloadModel();
}
