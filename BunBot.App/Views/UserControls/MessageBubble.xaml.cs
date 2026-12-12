using MdXaml;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WpfMath.Controls;

namespace BunBot.App.Views.UserControls;

public partial class MessageBubble : UserControl
{
    private static readonly Regex BlockMathRegex = new(
        @"(?s)(\$\$|\s*\\\[)(.+?)(\$\$|\\\]\s*)",
        RegexOptions.Compiled);

    private static readonly Regex InlineMathRegex = new(
        @"(?<!\$)\$(?!\$)([^$\r\n]+?)\$(?!\$)|\\\((.+?)\\\)",
        RegexOptions.Compiled);

    private readonly DispatcherTimer _renderThrottleTimer;
    private bool _pendingRender;

    #region Dependency Properties

    public static readonly DependencyProperty RoleProperty =
        DependencyProperty.Register(nameof(Role), typeof(string),
            typeof(MessageBubble), new PropertyMetadata("assistant", OnRoleChanged));

    public string Role
    {
        get => (string)GetValue(RoleProperty);
        set => SetValue(RoleProperty, value);
    }

    public static readonly DependencyProperty MessageTextProperty =
        DependencyProperty.Register(nameof(MessageText), typeof(string),
            typeof(MessageBubble), new PropertyMetadata(string.Empty, OnMessageTextChanged));

    public string MessageText
    {
        get => (string)GetValue(MessageTextProperty);
        set => SetValue(MessageTextProperty, value);
    }

    public static readonly DependencyProperty IsStreamingProperty =
        DependencyProperty.Register(nameof(IsStreaming), typeof(bool),
            typeof(MessageBubble), new PropertyMetadata(false, OnIsStreamingChanged));

    public bool IsStreaming
    {
        get => (bool)GetValue(IsStreamingProperty);
        set => SetValue(IsStreamingProperty, value);
    }

    public static readonly DependencyProperty RegenerateCommandProperty =
        DependencyProperty.Register(nameof(RegenerateCommand), typeof(ICommand),
            typeof(MessageBubble), new PropertyMetadata(null));

    public ICommand? RegenerateCommand
    {
        get => (ICommand?)GetValue(RegenerateCommandProperty);
        set => SetValue(RegenerateCommandProperty, value);
    }

    public static readonly DependencyProperty ShowRegenerateProperty =
        DependencyProperty.Register(nameof(ShowRegenerate), typeof(bool),
            typeof(MessageBubble), new PropertyMetadata(false));

    public bool ShowRegenerate
    {
        get => (bool)GetValue(ShowRegenerateProperty);
        set => SetValue(ShowRegenerateProperty, value);
    }

    #endregion

    public MessageBubble()
    {
        InitializeComponent();

        _renderThrottleTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(75)
        };
        _renderThrottleTimer.Tick += (_, _) =>
        {
            _renderThrottleTimer.Stop();
            if (_pendingRender)
            {
                _pendingRender = false;
                RenderAssistantContent();
            }
        };

        UpdateRoleVisibility();
    }

    private static void OnRoleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var bubble = (MessageBubble)d;
        bubble.UpdateRoleVisibility();
        bubble.RenderAssistantContent();
    }

    private static void OnMessageTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var bubble = (MessageBubble)d;
        if (bubble.Role == "user")
            return;

        if (bubble.IsStreaming)
        {
            bubble._pendingRender = true;
            if (!bubble._renderThrottleTimer.IsEnabled)
                bubble._renderThrottleTimer.Start();
        }
        else
        {
            bubble.RenderAssistantContent();
        }
    }

    private static void OnIsStreamingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var bubble = (MessageBubble)d;
        bubble.ActionsPanel.Visibility = bubble.IsStreaming ? Visibility.Collapsed : Visibility.Visible;

        if (!bubble.IsStreaming)
        {
            bubble._renderThrottleTimer.Stop();
            bubble._pendingRender = false;
            bubble.RenderAssistantContent();
        }
        else
        {
            bubble.RenderAssistantContent();
        }
    }

    private void UpdateRoleVisibility()
    {
        bool isUser = string.Equals(Role, "user", StringComparison.OrdinalIgnoreCase);
        UserBubble.Visibility = isUser ? Visibility.Visible : Visibility.Collapsed;
        AssistantBubble.Visibility = isUser ? Visibility.Collapsed : Visibility.Visible;
        ActionsPanel.Visibility = !isUser && !IsStreaming ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RenderAssistantContent()
    {
        if (string.Equals(Role, "user", StringComparison.OrdinalIgnoreCase))
            return;

        var text = MessageText ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            ContentHost.Children.Clear();
            ThinkingText.Visibility = IsStreaming ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        ThinkingText.Visibility = Visibility.Collapsed;
        ContentHost.Children.Clear();

        var matches = BlockMathRegex.Matches(text);
        int cursor = 0;

        foreach (Match match in matches)
        {
            if (match.Index > cursor)
            {
                var mdSlice = text[cursor..match.Index];
                if (!string.IsNullOrWhiteSpace(mdSlice))
                    AddMarkdownSegment(mdSlice);
            }

            var latex = match.Groups[2].Value.Trim();
            if (!string.IsNullOrEmpty(latex))
                AddBlockMathSegment(latex);

            cursor = match.Index + match.Length;
        }

        if (cursor < text.Length)
        {
            var tail = text[cursor..];
            if (!string.IsNullOrWhiteSpace(tail))
                AddMarkdownSegment(tail);
        }
    }

    private void AddMarkdownSegment(string markdownText)
    {
        // Replace inline math with placeholders before Markdown parsing, then swap into InlineUIContainers
        var inlineEquations = new Dictionary<string, string>();
        var sanitized = InlineMathRegex.Replace(markdownText, m =>
        {
            var tex = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
            var token = $"BUNBOTMATH{inlineEquations.Count}END";
            inlineEquations[token] = tex.Trim();
            return token;
        });

        FlowDocument doc;
        try
        {
            var engine = new Markdown();
            doc = engine.Transform(sanitized);
        }
        catch
        {
            doc = new FlowDocument(new Paragraph(new Run(markdownText)));
        }

        ApplyThemeToFlowDocument(doc);

        if (inlineEquations.Count > 0)
            InjectInlineMath(doc, inlineEquations);

        var viewer = new FlowDocumentScrollViewer
        {
            Document = doc,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            IsToolBarVisible = false,
            Padding = new Thickness(0),
            Margin = new Thickness(0),
            Background = Brushes.Transparent
        };

        ContentHost.Children.Add(viewer);
    }

    private void AddBlockMathSegment(string latex)
    {
        try
        {
            var formula = new FormulaControl
            {
                Formula = latex,
                Scale = 18,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 10, 0, 10)
            };
            formula.SetResourceReference(ForegroundProperty, "OnSurfaceBrush");

            var scroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = formula
            };
            ContentHost.Children.Add(scroll);
        }
        catch
        {
            var fallback = new TextBlock
            {
                Text = latex,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 8)
            };
            fallback.SetResourceReference(ForegroundProperty, "OnSurfaceVariantBrush");
            ContentHost.Children.Add(fallback);
        }
    }

    private void ApplyThemeToFlowDocument(FlowDocument doc)
    {
        doc.PagePadding = new Thickness(0);
        doc.FontFamily = (FontFamily)FindResource("FontPrimary");
        doc.FontSize = (double)FindResource("FontSize14");
        doc.SetResourceReference(FlowDocument.ForegroundProperty, "OnSurfaceBrush");
    }

    private void InjectInlineMath(FlowDocument doc, Dictionary<string, string> equations)
    {
        var runs = GetAllRuns(doc.Blocks).ToList();
        foreach (var run in runs)
        {
            var runText = run.Text;
            if (string.IsNullOrEmpty(runText)) continue;

            var matchedKeys = equations.Keys.Where(k => runText.Contains(k, StringComparison.Ordinal)).ToList();
            if (matchedKeys.Count == 0) continue;

            if (run.Parent is not Paragraph paragraph) continue;

            var parts = Regex.Split(runText, $"({string.Join("|", matchedKeys.Select(Regex.Escape))})");
            var insertAfter = (Inline)run;

            foreach (var part in parts)
            {
                if (string.IsNullOrEmpty(part)) continue;

                Inline newInline;
                if (equations.TryGetValue(part, out var latex))
                {
                    try
                    {
                        var formula = new FormulaControl
                        {
                            Formula = latex,
                            Scale = 14,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(2, 0, 2, 0)
                        };
                        formula.SetResourceReference(ForegroundProperty, "OnSurfaceBrush");
                        newInline = new InlineUIContainer(formula) { BaselineAlignment = BaselineAlignment.Center };
                    }
                    catch
                    {
                        newInline = new Run(latex);
                    }
                }
                else
                {
                    newInline = new Run(part);
                }

                paragraph.Inlines.InsertAfter(insertAfter, newInline);
                insertAfter = newInline;
            }

            paragraph.Inlines.Remove(run);
        }
    }

    private static IEnumerable<Run> GetAllRuns(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            if (block is Paragraph p)
            {
                foreach (var inline in p.Inlines)
                {
                    if (inline is Run r) yield return r;
                    else if (inline is Span s)
                    {
                        foreach (var nested in GetSpanRuns(s))
                            yield return nested;
                    }
                }
            }
            else if (block is List list)
            {
                foreach (var item in list.ListItems)
                    foreach (var r in GetAllRuns(item.Blocks))
                        yield return r;
            }
            else if (block is Section section)
            {
                foreach (var r in GetAllRuns(section.Blocks))
                    yield return r;
            }
        }
    }

    private static IEnumerable<Run> GetSpanRuns(Span span)
    {
        foreach (var inline in span.Inlines)
        {
            if (inline is Run r) yield return r;
            else if (inline is Span nested)
                foreach (var nr in GetSpanRuns(nested))
                    yield return nr;
        }
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(MessageText))
            Clipboard.SetText(MessageText);
    }
}
