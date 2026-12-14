using MaterialDesignThemes.Wpf;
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
    private static readonly Regex FencedCodeRegex = new(
        @"(?ms)^[ \t]*```[ \t]*([a-zA-Z0-9_+-]*)[ \t]*\r?\n?(.*?)(?:^[ \t]*```[ \t]*$|\z)",
        RegexOptions.Compiled);

    private static readonly Regex BlockMathRegex = new(
        @"(?s)(?:\$\$(.+?)\$\$|\\\[(.+?)\\\]|\\begin\{(?:aligned|align\*?|equation\*?|gather\*?)\}(.+?)\\end\{(?:aligned|align\*?|equation\*?|gather\*?)\})",
        RegexOptions.Compiled);

    private static readonly Regex InlineMathRegex = new(
        @"(?<!\$)\$(?!\$|\s)([^$\r\n]*?\S)\$(?!\$)|(?<!\$)\$(?!\$|\s)(\S)\$(?!\$)|\\\((.+?)\\\)",
        RegexOptions.Compiled);

    private static readonly FontFamily CodeFontFamily = new("Cascadia Mono, Consolas, Courier New");
    private static readonly FontFamily MathFallbackFontFamily = new("Cambria Math, Georgia, Times New Roman");

    private readonly DispatcherTimer _renderThrottleTimer;
    private bool _pendingRender;
    private string? _lastRenderedText;
    private bool _lastRenderedStreaming;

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
            Interval = TimeSpan.FromMilliseconds(110)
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
        if (string.Equals(text, _lastRenderedText, StringComparison.Ordinal) &&
            IsStreaming == _lastRenderedStreaming)
        {
            return;
        }

        _lastRenderedText = text;
        _lastRenderedStreaming = IsStreaming;

        if (string.IsNullOrWhiteSpace(text))
        {
            ContentHost.Children.Clear();
            ThinkingText.Visibility = IsStreaming ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        ThinkingText.Visibility = Visibility.Collapsed;
        ContentHost.Children.Clear();

        try
        {
            // Split fenced code blocks first so code is rendered in ChatGPT-style cards
            var codeMatches = FencedCodeRegex.Matches(text);
            int cursor = 0;

            foreach (Match codeMatch in codeMatches)
            {
                if (codeMatch.Index > cursor)
                    RenderTextWithMath(text[cursor..codeMatch.Index]);

                var lang = codeMatch.Groups[1].Value.Trim();
                var body = codeMatch.Groups[2].Value.Trim('\r', '\n');

                if (IsLatexBlock(lang, body))
                    AddBlockMathSegment(body);
                else
                    AddCodeBlockSegment(lang, body);

                cursor = codeMatch.Index + codeMatch.Length;
            }

            if (cursor < text.Length)
                RenderTextWithMath(text[cursor..]);
        }
        catch
        {
            // Safe plain-text fallback so malformed Markdown/LaTeX never breaks rendering
            ContentHost.Children.Clear();
            var fallback = new TextBlock
            {
                Text = text,
                FontFamily = (FontFamily)FindResource("FontPrimary"),
                FontSize = (double)FindResource("FontSize16"),
                TextWrapping = TextWrapping.Wrap
            };
            fallback.SetResourceReference(TextBlock.ForegroundProperty, "OnSurfaceBrush");
            ContentHost.Children.Add(fallback);
        }
    }

    private void RenderTextWithMath(string slice)
    {
        var matches = BlockMathRegex.Matches(slice);
        int cursor = 0;

        foreach (Match match in matches)
        {
            if (match.Index > cursor)
            {
                var mdSlice = slice[cursor..match.Index];
                if (!string.IsNullOrWhiteSpace(mdSlice))
                    AddMarkdownSegment(mdSlice);
            }

            var latex = match.Groups[1].Success ? match.Groups[1].Value
                : match.Groups[2].Success ? match.Groups[2].Value
                : match.Groups[3].Value;

            latex = latex.Trim();
            if (!string.IsNullOrEmpty(latex))
                AddBlockMathSegment(latex);

            cursor = match.Index + match.Length;
        }

        if (cursor < slice.Length)
        {
            var tail = slice[cursor..];
            if (!string.IsNullOrWhiteSpace(tail))
                AddMarkdownSegment(tail);
        }
    }

    private static bool IsLatexBlock(string lang, string body)
    {
        if (lang.Equals("latex", StringComparison.OrdinalIgnoreCase) ||
            lang.Equals("tex", StringComparison.OrdinalIgnoreCase) ||
            lang.Equals("math", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.IsNullOrEmpty(lang) &&
               (body.Contains("\\begin{", StringComparison.Ordinal) ||
                body.Contains("\\frac{", StringComparison.Ordinal) ||
                body.Contains("\\int", StringComparison.Ordinal) ||
                body.Contains("\\oint", StringComparison.Ordinal));
    }

    private void AddCodeBlockSegment(string language, string code)
    {
        var outer = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 6, 0, 14),
            ClipToBounds = true
        };
        outer.SetResourceReference(Border.BackgroundProperty, "SurfaceContainerBrush");
        outer.SetResourceReference(Border.BorderBrushProperty, "OutlineVariantBrush");

        var layout = new StackPanel();

        // Header bar (language name + Copy button)
        var header = new Border
        {
            Padding = new Thickness(14, 7, 10, 7)
        };
        header.SetResourceReference(Border.BackgroundProperty, "SurfaceContainerHighBrush");

        var headerGrid = new Grid();
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var langLabel = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(language) ? "code" : language.ToLowerInvariant(),
            FontFamily = (FontFamily)FindResource("FontPrimary"),
            FontSize = (double)FindResource("FontSize12"),
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center
        };
        langLabel.SetResourceReference(TextBlock.ForegroundProperty, "OnSurfaceVariantBrush");
        Grid.SetColumn(langLabel, 0);

        var copyIcon = new PackIcon
        {
            Kind = PackIconKind.ContentCopy,
            Width = 14,
            Height = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 5, 0)
        };
        copyIcon.SetResourceReference(PackIcon.ForegroundProperty, "OnSurfaceVariantBrush");

        var copyText = new TextBlock
        {
            Text = "Copy code",
            FontFamily = (FontFamily)FindResource("FontPrimary"),
            FontSize = (double)FindResource("FontSize12"),
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center
        };
        copyText.SetResourceReference(TextBlock.ForegroundProperty, "OnSurfaceVariantBrush");

        var copyStack = new StackPanel { Orientation = Orientation.Horizontal };
        copyStack.Children.Add(copyIcon);
        copyStack.Children.Add(copyText);

        var copyBtn = new Button
        {
            Content = copyStack,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(8, 3, 8, 3),
            Cursor = Cursors.Hand,
            ToolTip = "Copy code",
            FocusVisualStyle = null
        };
        copyBtn.Click += (_, _) =>
        {
            try { Clipboard.SetText(code); } catch { }
            copyIcon.Kind = PackIconKind.Check;
            copyText.Text = "Copied";
            copyBtn.ToolTip = "Copied!";
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                copyIcon.Kind = PackIconKind.ContentCopy;
                copyText.Text = "Copy code";
                copyBtn.ToolTip = "Copy code";
            };
            timer.Start();
        };
        Grid.SetColumn(copyBtn, 1);

        headerGrid.Children.Add(langLabel);
        headerGrid.Children.Add(copyBtn);
        header.Child = headerGrid;
        layout.Children.Add(header);

        // Code body (horizontal scroll only — no Win32 vertical scroll arrows)
        var codeBox = new TextBox
        {
            Text = code,
            IsReadOnly = true,
            IsReadOnlyCaretVisible = false,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            FontFamily = CodeFontFamily,
            FontSize = (double)FindResource("FontSize14"),
            TextWrapping = TextWrapping.NoWrap,
            Padding = new Thickness(14, 12, 14, 12),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        codeBox.SetResourceReference(TextBox.ForegroundProperty, "OnSurfaceBrush");
        codeBox.PreviewMouseWheel += ForwardMouseWheelToParent;
        layout.Children.Add(codeBox);

        outer.Child = layout;
        ContentHost.Children.Add(outer);
    }

    private void AddMarkdownSegment(string markdownText)
    {
        // Replace inline math with placeholders before Markdown parsing, then swap into InlineUIContainers
        var inlineEquations = new Dictionary<string, string>();
        var sanitized = InlineMathRegex.Replace(markdownText, m =>
        {
            var tex = m.Groups[1].Success ? m.Groups[1].Value
                : m.Groups[2].Success ? m.Groups[2].Value
                : m.Groups[3].Value;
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
        viewer.PreviewMouseWheel += ForwardMouseWheelToParent;

        ContentHost.Children.Add(viewer);
    }

    private void AddBlockMathSegment(string latex)
    {
        var card = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16, 12, 16, 12),
            Margin = new Thickness(0, 6, 0, 14)
        };
        card.SetResourceReference(Border.BackgroundProperty, "SurfaceContainerBrush");

        var linesStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        var cleanLines = NormalizeLatexLines(latex);

        foreach (var line in cleanLines)
        {
            try
            {
                var formula = new FormulaControl
                {
                    Formula = line,
                    Scale = 20,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                };
                formula.SetResourceReference(ForegroundProperty, "OnSurfaceBrush");
                linesStack.Children.Add(formula);
            }
            catch
            {
                var fallback = new TextBlock
                {
                    Text = line,
                    FontFamily = MathFallbackFontFamily,
                    FontSize = (double)FindResource("FontSize16"),
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                };
                fallback.SetResourceReference(ForegroundProperty, "OnSurfaceBrush");
                linesStack.Children.Add(fallback);
            }
        }

        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = linesStack
        };
        scroll.PreviewMouseWheel += ForwardMouseWheelToParent;

        card.Child = scroll;
        ContentHost.Children.Add(card);
    }

    private static IReadOnlyList<string> NormalizeLatexLines(string latex)
    {
        var trimmed = Regex.Replace(latex, @"\\(?:begin|end)\{(?:aligned|align\*?|equation\*?|gather\*?)\}", string.Empty);
        trimmed = trimmed.Replace(@"\displaystyle", string.Empty).Replace(@"\limits", string.Empty);
        var parts = Regex.Split(trimmed, @"\\\\")
            .Select(p => p.Replace("&=", "=").Replace("=&", "=").Replace("&", " ").Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .ToList();

        return parts.Count > 0 ? parts : new List<string> { latex };
    }

    private void ApplyThemeToFlowDocument(FlowDocument doc)
    {
        doc.PagePadding = new Thickness(0);
        doc.FontFamily = (FontFamily)FindResource("FontPrimary");
        doc.FontSize = (double)FindResource("FontSize16");
        doc.LineHeight = 26;
        doc.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        doc.SetResourceReference(FlowDocument.ForegroundProperty, "OnSurfaceBrush");

        foreach (var block in doc.Blocks)
        {
            if (block is Paragraph p)
            {
                p.Margin = new Thickness(0, 0, 0, 12);
                p.LineHeight = 26;
            }
            else if (block is List list)
            {
                list.Margin = new Thickness(0, 2, 0, 12);
                list.Padding = new Thickness(22, 0, 0, 0);
                foreach (var item in list.ListItems)
                {
                    item.Margin = new Thickness(0, 3, 0, 3);
                    foreach (var b in item.Blocks)
                    {
                        if (b is Paragraph lp)
                        {
                            lp.Margin = new Thickness(0, 0, 0, 4);
                            lp.LineHeight = 25;
                        }
                    }
                }
            }
            else if (block is Table table)
            {
                table.Margin = new Thickness(0, 6, 0, 14);
                table.CellSpacing = 0;
                table.SetResourceReference(Table.BorderBrushProperty, "OutlineVariantBrush");
                table.BorderThickness = new Thickness(1);
                for (int g = 0; g < table.RowGroups.Count; g++)
                {
                    var group = table.RowGroups[g];
                    for (int r = 0; r < group.Rows.Count; r++)
                    {
                        var row = group.Rows[r];
                        if (g == 0 && r == 0)
                            row.SetResourceReference(TableRow.BackgroundProperty, "SurfaceContainerHighBrush");

                        foreach (var cell in row.Cells)
                        {
                            cell.Padding = new Thickness(10, 7, 10, 7);
                            cell.BorderThickness = new Thickness(0, 0, 1, 1);
                            cell.SetResourceReference(TableCell.BorderBrushProperty, "OutlineVariantBrush");
                        }
                    }
                }
            }
            else if (block is Section section)
            {
                section.Margin = new Thickness(0, 4, 0, 12);
                section.Padding = new Thickness(12, 2, 0, 2);
                section.BorderThickness = new Thickness(3, 0, 0, 0);
                section.SetResourceReference(Section.BorderBrushProperty, "PrimaryBrush");
                section.SetResourceReference(Section.ForegroundProperty, "OnSurfaceVariantBrush");
            }
        }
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
                            Scale = 16,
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

    private void ForwardMouseWheelToParent(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled) return;
        e.Handled = true;
        var wheelEvent = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = MouseWheelEvent,
            Source = sender
        };
        if (VisualTreeHelper.GetParent(this) is UIElement parent)
            parent.RaiseEvent(wheelEvent);
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(MessageText)) return;

        try { Clipboard.SetText(MessageText); } catch { }
        CopyButton.PackIconKind = PackIconKind.Check;
        CopyButton.ToolTip = "Copied!";
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            CopyButton.PackIconKind = PackIconKind.ContentCopy;
            CopyButton.ToolTip = "Copy response";
        };
        timer.Start();
    }
}
