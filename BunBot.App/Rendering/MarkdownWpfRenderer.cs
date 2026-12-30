using BunBot.App.Services.Interfaces;
using BunBot.Services.Markdown;
using MaterialDesignThemes.Wpf;
using Markdig.Extensions.Mathematics;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using MdBlock = Markdig.Syntax.Block;
using MdTable = Markdig.Extensions.Tables.Table;
using MdTableRow = Markdig.Extensions.Tables.TableRow;
using MdTableCell = Markdig.Extensions.Tables.TableCell;

namespace BunBot.App.Rendering;

/// <summary>
/// Renders Markdig AST blocks directly into native WPF controls using BunBot's
/// Material 3 typography and semantic color tokens via DynamicResource.
/// </summary>
public sealed class MarkdownWpfRenderer
{
    private static readonly FontFamily CodeFontFamily = new("Cascadia Mono, Consolas, Courier New");

    private readonly IThemeService? _themeService;
    private readonly Action<UIElement, MouseWheelEventArgs>? _forwardMouseWheel;

    public MarkdownWpfRenderer(
        IThemeService? themeService,
        Action<UIElement, MouseWheelEventArgs>? forwardMouseWheel = null)
    {
        _themeService = themeService;
        _forwardMouseWheel = forwardMouseWheel;
    }

    public FrameworkElement RenderBlock(
        MdBlock block,
        bool isFirst = false,
        bool isQuoteContext = false,
        bool isTightListItem = false,
        int listDepth = 0)
    {
        return block switch
        {
            HeadingBlock heading => RenderHeading(heading, isFirst, isQuoteContext),
            ParagraphBlock paragraph => RenderParagraph(paragraph, isQuoteContext, isTightListItem),
            ListBlock list => RenderList(list, listDepth, isQuoteContext),
            MdTable table => RenderTable(table),
            QuoteBlock quote => RenderQuote(quote),
            ThematicBreakBlock => RenderThematicBreak(),
            MathBlock math => MathBlockView.CreateBlock(math.Lines.ToString(), _forwardMouseWheel),
            CodeBlock code => RenderCodeBlock(code),
            HtmlBlock html => RenderPlainTextBlock(html.Lines.ToString(), isQuoteContext),
            _ => RenderContainerFallback(block, isQuoteContext, listDepth)
        };
    }

    private FrameworkElement RenderHeading(HeadingBlock heading, bool isFirst, bool isQuoteContext)
    {
        var (fontSize, fontWeight, topMargin, bottomMargin, isMuted) = heading.Level switch
        {
            1 => (24.0, FontWeights.Bold, isFirst ? 0.0 : 18.0, 8.0, false),
            2 => (20.0, FontWeights.SemiBold, isFirst ? 0.0 : 16.0, 6.0, false),
            3 => (18.0, FontWeights.SemiBold, isFirst ? 0.0 : 14.0, 5.0, false),
            4 => (16.0, FontWeights.SemiBold, isFirst ? 0.0 : 12.0, 4.0, false),
            5 => (15.0, FontWeights.Medium, isFirst ? 0.0 : 10.0, 3.0, false),
            _ => (14.0, FontWeights.Medium, isFirst ? 0.0 : 10.0, 3.0, true)
        };

        var tb = new TextBlock
        {
            FontSize = fontSize,
            FontWeight = fontWeight,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = fontSize + 8
        };
        tb.SetResourceReference(TextBlock.FontFamilyProperty, "FontPrimary");
        tb.SetResourceReference(
            TextBlock.ForegroundProperty,
            isMuted || isQuoteContext ? "OnSurfaceVariantBrush" : "OnSurfaceBrush");

        if (heading.Inline != null)
            AppendInlines(tb.Inlines, heading.Inline, isQuoteContext);

        if (heading.Level == 1)
        {
            var stack = new StackPanel
            {
                Margin = new Thickness(0, topMargin, 0, bottomMargin)
            };
            tb.Margin = new Thickness(0);
            stack.Children.Add(tb);

            var divider = new Border
            {
                Height = 1,
                Margin = new Thickness(0, 6, 0, 0),
                Opacity = 0.6
            };
            divider.SetResourceReference(Border.BackgroundProperty, "OutlineVariantBrush");
            stack.Children.Add(divider);
            return stack;
        }

        tb.Margin = new Thickness(0, topMargin, 0, bottomMargin);
        return tb;
    }

    private FrameworkElement RenderParagraph(
        ParagraphBlock paragraph,
        bool isQuoteContext,
        bool isTightListItem,
        bool skipLeadingTaskList = false,
        TextAlignment textAlignment = TextAlignment.Left,
        FontWeight? fontWeight = null,
        double? bottomMarginOverride = null)
    {
        var tb = new TextBlock
        {
            FontSize = 16,
            LineHeight = 25,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = textAlignment,
            Margin = new Thickness(0, 0, 0, bottomMarginOverride ?? (isTightListItem ? 3 : 10))
        };
        tb.SetResourceReference(TextBlock.FontFamilyProperty, "FontPrimary");
        tb.SetResourceReference(
            TextBlock.ForegroundProperty,
            isQuoteContext ? "OnSurfaceVariantBrush" : "OnSurfaceBrush");

        if (fontWeight.HasValue)
            tb.FontWeight = fontWeight.Value;

        if (paragraph.Inline != null)
            AppendInlines(tb.Inlines, paragraph.Inline, isQuoteContext, skipLeadingTaskList);

        return tb;
    }

    private FrameworkElement RenderList(ListBlock list, int depth, bool isQuoteContext)
    {
        var stack = new StackPanel
        {
            Margin = new Thickness(0, depth == 0 ? 2 : 4, 0, depth == 0 ? 12 : 4)
        };

        int orderIndex = 1;
        if (list.IsOrdered && !string.IsNullOrWhiteSpace(list.OrderedStart) &&
            int.TryParse(list.OrderedStart, out var parsedStart))
        {
            orderIndex = parsedStart;
        }

        foreach (var child in list)
        {
            if (child is not ListItemBlock item)
                continue;

            var row = new Grid
            {
                Margin = new Thickness(0, 2, 0, 3)
            };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var taskList = FindLeadingTaskList(item);
            FrameworkElement marker;
            bool skipTaskInline = false;

            if (taskList != null)
            {
                marker = CreateTaskCheckbox(taskList.Checked);
                skipTaskInline = true;
            }
            else if (list.IsOrdered)
            {
                var num = new TextBlock
                {
                    Text = $"{orderIndex}.",
                    FontSize = 15,
                    FontWeight = FontWeights.Medium,
                    TextAlignment = TextAlignment.Right,
                    Margin = new Thickness(0, 1, 6, 0),
                    VerticalAlignment = VerticalAlignment.Top
                };
                num.SetResourceReference(TextBlock.FontFamilyProperty, "FontPrimary");
                num.SetResourceReference(TextBlock.ForegroundProperty, "OnSurfaceVariantBrush");
                marker = num;
                orderIndex++;
            }
            else
            {
                var glyph = depth switch
                {
                    0 => "•",
                    1 => "◦",
                    _ => "▪"
                };
                var bullet = new TextBlock
                {
                    Text = glyph,
                    FontSize = depth == 0 ? 17 : 15,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, depth == 0 ? -1 : 1, 2, 0),
                    VerticalAlignment = VerticalAlignment.Top
                };
                bullet.SetResourceReference(TextBlock.FontFamilyProperty, "FontPrimary");
                bullet.SetResourceReference(
                    TextBlock.ForegroundProperty,
                    depth == 0 ? "PrimaryBrush" : "OnSurfaceVariantBrush");
                marker = bullet;
            }

            Grid.SetColumn(marker, 0);
            row.Children.Add(marker);

            var contentStack = new StackPanel();
            bool isFirstChild = true;
            for (int c = 0; c < item.Count; c++)
            {
                var itemChild = item[c];
                bool isLastChild = c == item.Count - 1;
                FrameworkElement rendered;
                if (itemChild is ParagraphBlock p)
                {
                    rendered = RenderParagraph(
                        p,
                        isQuoteContext,
                        isTightListItem: true,
                        skipLeadingTaskList: isFirstChild && skipTaskInline,
                        bottomMarginOverride: isLastChild ? 0 : 4);
                }
                else
                {
                    rendered = RenderBlock(itemChild, isFirstChild, isQuoteContext, isTightListItem: true, listDepth: depth + 1);
                }

                contentStack.Children.Add(rendered);
                isFirstChild = false;
            }

            Grid.SetColumn(contentStack, 1);
            row.Children.Add(contentStack);
            stack.Children.Add(row);
        }

        return stack;
    }

    private FrameworkElement RenderTable(MdTable table)
    {
        var outer = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 8, 0, 14),
            ClipToBounds = true
        };
        outer.SetResourceReference(Border.BorderBrushProperty, "OutlineVariantBrush");
        outer.SetResourceReference(Border.BackgroundProperty, "SurfaceContainerLowBrush");

        var grid = new Grid();
        int colCount = Math.Max(1, table.ColumnDefinitions.Count);
        foreach (var child in table)
        {
            if (child is MdTableRow tr)
                colCount = Math.Max(colCount, tr.Count);
        }

        for (int c = 0; c < colCount; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var rows = table.OfType<MdTableRow>().ToList();
        int bodyRowIndex = 0;

        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            bool isLastRow = r == rows.Count - 1;
            bool isZebra = !row.IsHeader && (bodyRowIndex % 2 == 1);
            if (!row.IsHeader)
                bodyRowIndex++;

            for (int c = 0; c < colCount; c++)
            {
                bool isLastCol = c == colCount - 1;
                var cellBorder = new Border
                {
                    Padding = new Thickness(12, 8, 12, 8),
                    BorderThickness = new Thickness(0, 0, isLastCol ? 0 : 1, isLastRow ? 0 : 1)
                };
                cellBorder.SetResourceReference(Border.BorderBrushProperty, "OutlineVariantBrush");

                if (row.IsHeader)
                    cellBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceContainerHighBrush");
                else if (isZebra)
                    cellBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceContainerBrush");

                if (c < row.Count && row[c] is MdTableCell cell)
                {
                    var alignment = GetColumnAlignment(table, c);
                    var cellStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

                    for (int ci = 0; ci < cell.Count; ci++)
                    {
                        var cellBlock = cell[ci];
                        if (cellBlock is ParagraphBlock cp)
                        {
                            var tb = RenderParagraph(
                                cp,
                                isQuoteContext: false,
                                isTightListItem: true,
                                textAlignment: alignment,
                                fontWeight: row.IsHeader ? FontWeights.SemiBold : null,
                                bottomMarginOverride: ci == cell.Count - 1 ? 0 : 4);
                            tb.SetValue(TextBlock.FontSizeProperty, 14.0);
                            tb.SetValue(TextBlock.LineHeightProperty, 21.0);
                            cellStack.Children.Add(tb);
                        }
                        else
                        {
                            cellStack.Children.Add(RenderBlock(cellBlock, ci == 0, isTightListItem: true));
                        }
                    }

                    cellBorder.Child = cellStack;
                }

                Grid.SetRow(cellBorder, r);
                Grid.SetColumn(cellBorder, c);
                grid.Children.Add(cellBorder);
            }
        }

        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = grid
        };
        if (_forwardMouseWheel != null)
            scroll.PreviewMouseWheel += (s, e) => _forwardMouseWheel((UIElement)s, e);

        outer.Child = scroll;
        return outer;
    }

    private FrameworkElement RenderQuote(QuoteBlock quote)
    {
        var border = new Border
        {
            BorderThickness = new Thickness(3, 0, 0, 0),
            Padding = new Thickness(14, 4, 8, 4),
            Margin = new Thickness(0, 6, 0, 12)
        };
        border.SetResourceReference(Border.BorderBrushProperty, "PrimaryBrush");

        var stack = new StackPanel();
        for (int i = 0; i < quote.Count; i++)
        {
            var child = quote[i];
            var el = RenderBlock(child, isFirst: i == 0, isQuoteContext: true, isTightListItem: i == quote.Count - 1);
            stack.Children.Add(el);
        }

        border.Child = stack;
        return border;
    }

    private static FrameworkElement RenderThematicBreak()
    {
        var line = new Border
        {
            Height = 1,
            Margin = new Thickness(0, 14, 0, 14),
            Opacity = 0.75
        };
        line.SetResourceReference(Border.BackgroundProperty, "OutlineVariantBrush");
        return line;
    }

    private FrameworkElement RenderCodeBlock(CodeBlock codeBlock)
    {
        var language = codeBlock is FencedCodeBlock fcb ? fcb.Info : null;
        var code = codeBlock.Lines.ToString().TrimEnd('\r', '\n');

        if (BunBotMarkdownPipeline.IsLatexCodeBlock(language, code))
            return MathBlockView.CreateBlock(code, _forwardMouseWheel);

        return new CodeBlockView(language, code, _themeService, _forwardMouseWheel);
    }

    private FrameworkElement RenderContainerFallback(MdBlock block, bool isQuoteContext, int listDepth)
    {
        if (block is ContainerBlock container && container.Count > 0)
        {
            var stack = new StackPanel();
            for (int i = 0; i < container.Count; i++)
                stack.Children.Add(RenderBlock(container[i], i == 0, isQuoteContext, listDepth: listDepth));
            return stack;
        }

        return new Border();
    }

    private static FrameworkElement RenderPlainTextBlock(string text, bool isQuoteContext)
    {
        var tb = new TextBlock
        {
            Text = text.TrimEnd('\r', '\n'),
            FontSize = 15,
            LineHeight = 23,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        };
        tb.SetResourceReference(TextBlock.FontFamilyProperty, "FontPrimary");
        tb.SetResourceReference(
            TextBlock.ForegroundProperty,
            isQuoteContext ? "OnSurfaceVariantBrush" : "OnSurfaceBrush");
        return tb;
    }

    private void AppendInlines(
        InlineCollection target,
        ContainerInline container,
        bool isQuoteContext,
        bool skipLeadingTaskList = false)
    {
        bool skippedTask = false;
        bool skipNextLeadingSpace = false;

        foreach (var inline in container)
        {
            if (skipLeadingTaskList && !skippedTask && inline is TaskList)
            {
                skippedTask = true;
                skipNextLeadingSpace = true;
                continue;
            }

            if (skipNextLeadingSpace && inline is LiteralInline leadingLit)
            {
                skipNextLeadingSpace = false;
                var trimmedStart = leadingLit.Content.ToString().TrimStart(' ');
                if (!string.IsNullOrEmpty(trimmedStart))
                    target.Add(new Run(trimmedStart));
                continue;
            }
            skipNextLeadingSpace = false;

            switch (inline)
            {
                case LiteralInline lit:
                    target.Add(new Run(lit.Content.ToString()));
                    break;

                case LineBreakInline lb:
                    target.Add(lb.IsHard ? new LineBreak() : new Run(" "));
                    break;

                case CodeInline code:
                    target.Add(CreateInlineCode(code.Content));
                    break;

                case MathInline math:
                    var mathEl = MathBlockView.CreateInline(math.Content.ToString());
                    target.Add(new InlineUIContainer(mathEl)
                    {
                        BaselineAlignment = BaselineAlignment.Center
                    });
                    break;

                case TaskList task:
                    target.Add(new InlineUIContainer(CreateTaskCheckbox(task.Checked))
                    {
                        BaselineAlignment = BaselineAlignment.Center
                    });
                    break;

                case EmphasisInline emphasis:
                    AppendEmphasis(target, emphasis, isQuoteContext);
                    break;

                case LinkInline link:
                    AppendLink(target, link, isQuoteContext);
                    break;

                case AutolinkInline autoLink:
                    AppendAutoLink(target, autoLink);
                    break;

                case HtmlInline html:
                    target.Add(new Run(html.Tag));
                    break;

                case ContainerInline nested:
                    AppendInlines(target, nested, isQuoteContext);
                    break;
            }
        }
    }

    private void AppendEmphasis(InlineCollection target, EmphasisInline emphasis, bool isQuoteContext)
    {
        Span span;
        if (emphasis.DelimiterChar == '~' && emphasis.DelimiterCount == 2)
        {
            span = new Span();
            span.TextDecorations.Add(TextDecorations.Strikethrough);
        }
        else if (emphasis.DelimiterChar == '^')
        {
            span = new Span { BaselineAlignment = BaselineAlignment.Superscript, FontSize = 11.5 };
        }
        else if (emphasis.DelimiterChar == '~')
        {
            span = new Span { BaselineAlignment = BaselineAlignment.Subscript, FontSize = 11.5 };
        }
        else if (emphasis.DelimiterCount >= 3)
        {
            var bold = new Bold();
            var italic = new Italic();
            AppendInlines(italic.Inlines, emphasis, isQuoteContext);
            bold.Inlines.Add(italic);
            target.Add(bold);
            return;
        }
        else if (emphasis.DelimiterCount == 2)
        {
            span = new Bold();
        }
        else
        {
            span = new Italic();
        }

        AppendInlines(span.Inlines, emphasis, isQuoteContext);
        target.Add(span);
    }

    private void AppendLink(InlineCollection target, LinkInline link, bool isQuoteContext)
    {
        var hyperlink = new Hyperlink();
        hyperlink.SetResourceReference(TextElement.ForegroundProperty, "PrimaryBrush");
        hyperlink.TextDecorations = TextDecorations.Underline;

        if (!string.IsNullOrWhiteSpace(link.Url))
        {
            var url = link.Url;
            hyperlink.ToolTip = url;
            hyperlink.Click += (_, _) => OpenExternalUrlSafely(url);
        }

        AppendInlines(hyperlink.Inlines, link, isQuoteContext);
        if (hyperlink.Inlines.Count == 0 && !string.IsNullOrEmpty(link.Url))
            hyperlink.Inlines.Add(new Run(link.Url));

        target.Add(hyperlink);
    }

    private static void AppendAutoLink(InlineCollection target, AutolinkInline autoLink)
    {
        var hyperlink = new Hyperlink(new Run(autoLink.Url));
        hyperlink.SetResourceReference(TextElement.ForegroundProperty, "PrimaryBrush");
        hyperlink.TextDecorations = TextDecorations.Underline;
        hyperlink.ToolTip = autoLink.Url;
        hyperlink.Click += (_, _) => OpenExternalUrlSafely(autoLink.Url);
        target.Add(hyperlink);
    }

    private static void OpenExternalUrlSafely(string rawUrl)
    {
        if (!Uri.TryCreate(rawUrl, UriKind.Absolute, out var uri))
            return;

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return;

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Ignore browser launch failures
        }
    }

    private static InlineUIContainer CreateInlineCode(string text)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontFamily = CodeFontFamily,
            FontSize = 13.5,
            VerticalAlignment = VerticalAlignment.Center
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "OnSurfaceBrush");

        var pill = new Border
        {
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(5, 1, 5, 1),
            Margin = new Thickness(1, 0, 1, 0),
            BorderThickness = new Thickness(0.5),
            Child = tb
        };
        pill.SetResourceReference(Border.BackgroundProperty, "SurfaceContainerHighBrush");
        pill.SetResourceReference(Border.BorderBrushProperty, "OutlineVariantBrush");

        return new InlineUIContainer(pill)
        {
            BaselineAlignment = BaselineAlignment.Center
        };
    }

    private static FrameworkElement CreateTaskCheckbox(bool isChecked)
    {
        var box = new Border
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1.5),
            Margin = new Thickness(0, 4, 4, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top
        };

        if (isChecked)
        {
            box.SetResourceReference(Border.BackgroundProperty, "PrimaryBrush");
            box.SetResourceReference(Border.BorderBrushProperty, "PrimaryBrush");
            var check = new PackIcon
            {
                Kind = PackIconKind.Check,
                Width = 12,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            check.SetResourceReference(PackIcon.ForegroundProperty, "OnPrimaryBrush");
            box.Child = check;
        }
        else
        {
            box.Background = Brushes.Transparent;
            box.SetResourceReference(Border.BorderBrushProperty, "OutlineBrush");
        }

        return box;
    }

    private static TaskList? FindLeadingTaskList(ListItemBlock item)
    {
        if (item.Count == 0 || item[0] is not ParagraphBlock p || p.Inline == null)
            return null;

        return p.Inline.FirstChild as TaskList;
    }

    private static TextAlignment GetColumnAlignment(MdTable table, int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= table.ColumnDefinitions.Count)
            return TextAlignment.Left;

        return table.ColumnDefinitions[columnIndex].Alignment switch
        {
            TableColumnAlign.Center => TextAlignment.Center,
            TableColumnAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Left
        };
    }
}
