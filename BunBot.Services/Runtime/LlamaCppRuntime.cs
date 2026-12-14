using BunBot.Services.Runtime;
using LLama;
using LLama.Common;
using LLama.Sampling;
using LLama.Transformers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Channels;

namespace BunBot.Services;

public class LlamaCppRuntime : IModelRuntime
{
    private const string DefaultSystemPrompt =
        "You are BunBot, a helpful, accurate local AI assistant.\n" +
        "Format your responses in clean Markdown:\n" +
        "- Use headings, bullet lists, and bold text for structure when helpful.\n" +
        "- Always put code in fenced code blocks with the language name (for example ```python).\n" +
        "- Write inline math using $...$ and display equations using $$...$$ on separate lines (never wrap math inside code blocks).";

    private LLamaWeights? _weights;
    private ModelParams? _modelParams;

    public bool IsModelLoaded => _weights != null;
    public string? LoadedModelId { get; private set; }

    public async Task LoadModelAsync(string modelId, string modelPath, int contextSize, int threads, int gpuLayers, CancellationToken ct = default)
    {
        await Task.Run(() =>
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
        }, ct).ConfigureAwait(false);
    }

    public async IAsyncEnumerable<string> InferAsync(
        IEnumerable<(string Role, string Content)> history,
        double temperature,
        int maxTokens,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        if (_weights == null || _modelParams == null)
            throw new InvalidOperationException("No model loaded.");

        var weights = _weights;
        var modelParams = _modelParams;
        var historySnapshot = history.ToList();
        var channel = Channel.CreateUnbounded<string>();

        _ = Task.Run(async () =>
        {
            try
            {
                var executor = new StatelessExecutor(weights, modelParams)
                {
                    ApplyTemplate = false
                };

                var prompt = FormatPrompt(weights, historySnapshot);

                var inferParams = new InferenceParams
                {
                    MaxTokens = maxTokens,
                    SamplingPipeline = new DefaultSamplingPipeline
                    {
                        Temperature = (float)temperature
                    }
                };

                await foreach (var token in executor.InferAsync(prompt, inferParams, ct).ConfigureAwait(false))
                {
                    if (ct.IsCancellationRequested)
                        break;

                    await channel.Writer.WriteAsync(token, ct).ConfigureAwait(false);
                }

                channel.Writer.TryComplete();
            }
            catch (Exception ex)
            {
                channel.Writer.TryComplete(ex);
            }
        }, CancellationToken.None);

        await foreach (var token in channel.Reader.ReadAllAsync(ct).ConfigureAwait(false))
        {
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
