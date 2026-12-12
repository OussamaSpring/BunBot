using BunBot.Services.Runtime;
using LLama;
using LLama.Common;
using LLama.Sampling;
using LLama.Transformers;
using System.Runtime.CompilerServices;
using System.Text;

namespace BunBot.Services;

public class LlamaCppRuntime : IModelRuntime
{
    private const string DefaultSystemPrompt =
        "You are BunBot, a helpful, concise local AI assistant.";

    private LLamaWeights? _weights;
    private ModelParams? _modelParams;

    public bool IsModelLoaded => _weights != null;
    public string? LoadedModelId { get; private set; }

    public Task LoadModelAsync(string modelId, string modelPath, int contextSize, int threads, int gpuLayers, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            UnloadModel(); // Unload any existing model before loading a new one

            _modelParams = new ModelParams(modelPath)
            {
                ContextSize = (uint)contextSize,
                Threads = threads,
                GpuLayerCount = gpuLayers,
            };

            _weights = LLamaWeights.LoadFromFile(_modelParams);
            LoadedModelId = modelId;
        }, ct);
    }

    public async IAsyncEnumerable<string> InferAsync(
        IEnumerable<(string Role, string Content)> history,
        double temperature,
        int maxTokens,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        if (_weights == null || _modelParams == null)
            throw new InvalidOperationException("No model loaded.");

        var executor = new StatelessExecutor(_weights, _modelParams)
        {
            ApplyTemplate = false
        };

        var prompt = FormatPrompt(_weights, history);

        var inferParams = new InferenceParams
        {
            MaxTokens = maxTokens,
            SamplingPipeline = new DefaultSamplingPipeline
            {
                Temperature = (float)temperature
            }
        };

        await foreach (var token in executor.InferAsync(prompt, inferParams, ct))
        {
            if (ct.IsCancellationRequested)
                yield break;

            yield return token;
        }
    }

    private static string FormatPrompt(
        LLamaWeights weights,
        IEnumerable<(string Role, string Content)> history)
    {
        try
        {
            var template = new LLamaTemplate(weights, strict: false)
            {
                AddAssistant = true
            };
            template.Add("system", DefaultSystemPrompt);

            foreach (var (role, content) in history)
                template.Add(role, content);

            var formatted = PromptTemplateTransformer.ToModelPrompt(template);
            if (!string.IsNullOrWhiteSpace(formatted))
                return formatted;
        }
        catch
        {
            // Fall back to generic role formatting if a GGUF lacks a chat template
        }

        var sb = new StringBuilder();
        sb.AppendLine($"System: {DefaultSystemPrompt}");
        foreach (var (role, content) in history)
            sb.AppendLine($"{role}: {content}");
        sb.Append("assistant: ");
        return sb.ToString();
    }

    public void UnloadModel()
    {
        _weights?.Dispose();
        _weights = null;
        _modelParams = null;
        LoadedModelId = null;
    }

    public void Dispose() => UnloadModel();
}
