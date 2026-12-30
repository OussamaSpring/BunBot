using BunBot.Services.Markdown;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfMath.Controls;

namespace BunBot.App.Rendering;

/// <summary>
/// Wraps WpfMath's FormulaControl for inline and display LaTeX with safe fallback text.
/// </summary>
public static class MathBlockView
{
    private static readonly FontFamily MathFallbackFontFamily = new("Cambria Math, Georgia, Times New Roman");

    public static FrameworkElement CreateInline(string latex)
    {
        var clean = latex.Trim();
        try
        {
            var formula = new FormulaControl
            {
                Formula = clean,
                Scale = 16,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 2, 0)
            };
            formula.SetResourceReference(Control.ForegroundProperty, "OnSurfaceBrush");
            return formula;
        }
        catch
        {
            var fallback = new TextBlock
            {
                Text = clean,
                FontFamily = MathFallbackFontFamily,
                FontSize = 15,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 2, 0)
            };
            fallback.SetResourceReference(TextBlock.ForegroundProperty, "OnSurfaceBrush");
            return fallback;
        }
    }

    public static Border CreateBlock(
        string latex,
        Action<UIElement, MouseWheelEventArgs>? forwardMouseWheel = null)
    {
        var card = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16, 12, 16, 12),
            Margin = new Thickness(0, 6, 0, 14)
        };
        card.SetResourceReference(Border.BackgroundProperty, "SurfaceContainerBrush");

        var linesStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        var cleanLines = BunBotMarkdownPipeline.NormalizeLatexLines(latex);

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
                formula.SetResourceReference(Control.ForegroundProperty, "OnSurfaceBrush");
                linesStack.Children.Add(formula);
            }
            catch
            {
                var fallback = new TextBlock
                {
                    Text = line,
                    FontFamily = MathFallbackFontFamily,
                    FontSize = 16,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                };
                fallback.SetResourceReference(TextBlock.ForegroundProperty, "OnSurfaceBrush");
                linesStack.Children.Add(fallback);
            }
        }

        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = linesStack
        };

        if (forwardMouseWheel != null)
            scroll.PreviewMouseWheel += (s, e) => forwardMouseWheel((UIElement)s, e);

        card.Child = scroll;
        return card;
    }
}
