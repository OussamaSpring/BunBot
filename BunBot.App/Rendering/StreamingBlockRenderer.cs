using BunBot.App.Services.Interfaces;
using BunBot.Services.Markdown;
using Markdig.Syntax;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BunBot.App.Rendering;

/// <summary>
/// Incrementally reconciles top-level Markdig AST blocks against a host StackPanel.
/// Settled blocks remain untouched in the visual tree while only changed/trailing
/// blocks re-render — and active CodeBlockViews update in-place during streaming.
/// </summary>
public sealed class StreamingBlockRenderer
{
    private readonly Panel _host;
    private readonly MarkdownWpfRenderer _renderer;
    private readonly List<RenderedEntry> _entries = new();

    public StreamingBlockRenderer(
        Panel host,
        IThemeService? themeService,
        Action<UIElement, MouseWheelEventArgs>? forwardMouseWheel = null)
    {
        _host = host;
        _renderer = new MarkdownWpfRenderer(themeService, forwardMouseWheel);
    }

    public void Clear()
    {
        _entries.Clear();
        _host.Children.Clear();
    }

    public void Render(string markdown, bool isStreaming)
    {
        var parsed = BunBotMarkdownPipeline.Parse(markdown);
        var blocks = parsed.Document;
        int blockCount = blocks.Count;

        for (int i = 0; i < blockCount; i++)
        {
            var block = blocks[i];
            var isFirst = i == 0;
            var key = $"{isFirst}:{BunBotMarkdownPipeline.GetBlockCacheKey(block, parsed.ProcessedText)}";

            if (i < _entries.Count)
            {
                var existing = _entries[i];

                // Unchanged block — keep visual untouched (zero flicker / layout churn)
                if (string.Equals(existing.Key, key, StringComparison.Ordinal))
                    continue;

                // Fast path: active streaming code block updates AvalonEdit text in-place
                if (block is CodeBlock cb &&
                    existing.Element is CodeBlockView codeView &&
                    !IsLatexCodeBlock(cb))
                {
                    var lang = cb is FencedCodeBlock fcb ? fcb.Info : null;
                    var code = cb.Lines.ToString().TrimEnd('\r', '\n');
                    codeView.UpdateCode(lang, code);
                    _entries[i] = new RenderedEntry(key, codeView);
                    continue;
                }

                // Replace only this changed block
                var replacement = _renderer.RenderBlock(block, isFirst);
                _host.Children.RemoveAt(i);
                _host.Children.Insert(i, replacement);
                _entries[i] = new RenderedEntry(key, replacement);
            }
            else
            {
                var element = _renderer.RenderBlock(block, isFirst);
                _host.Children.Add(element);
                _entries.Add(new RenderedEntry(key, element));
            }
        }

        // Trim excess blocks if the parsed block count shrank
        while (_entries.Count > blockCount)
        {
            int last = _entries.Count - 1;
            _host.Children.RemoveAt(last);
            _entries.RemoveAt(last);
        }

        // Tighten bottom margin of final block when rendering completes
        if (!isStreaming && _entries.Count > 0)
        {
            var lastEl = _entries[^1].Element;
            if (lastEl.Margin.Bottom > 0)
            {
                var m = lastEl.Margin;
                lastEl.Margin = new Thickness(m.Left, m.Top, m.Right, 0);
            }
        }
    }

    private static bool IsLatexCodeBlock(CodeBlock codeBlock)
    {
        var lang = codeBlock is FencedCodeBlock fcb ? fcb.Info : null;
        var code = codeBlock.Lines.ToString().TrimEnd('\r', '\n');
        return BunBotMarkdownPipeline.IsLatexCodeBlock(lang, code);
    }

    private sealed record RenderedEntry(string Key, FrameworkElement Element);
}
