using BunBot.App.Services.Interfaces;
using ICSharpCode.AvalonEdit;
using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace BunBot.App.Rendering;

/// <summary>
/// Native WPF rounded code card backed by AvalonEdit (read-only) with
/// Light/Dark theme-aware syntax highlighting, copy feedback, and in-place streaming updates.
/// </summary>
public sealed class CodeBlockView : Border
{
    private static readonly FontFamily CodeFontFamily = new("Cascadia Mono, Consolas, Courier New");

    private readonly TextBlock _langLabel;
    private readonly TextEditor _editor;
    private readonly IThemeService? _themeService;
    private readonly Action<UIElement, MouseWheelEventArgs>? _forwardMouseWheel;

    private string _language;
    private string _code;
    private bool _subscribedToTheme;

    public CodeBlockView(
        string? language,
        string code,
        IThemeService? themeService,
        Action<UIElement, MouseWheelEventArgs>? forwardMouseWheel = null)
    {
        _themeService = themeService;
        _forwardMouseWheel = forwardMouseWheel;
        _language = NormalizeLanguageLabel(language);
        _code = code ?? string.Empty;

        CornerRadius = new CornerRadius(12);
        BorderThickness = new Thickness(1);
        Margin = new Thickness(0, 6, 0, 14);
        ClipToBounds = true;
        SetResourceReference(BackgroundProperty, "SurfaceContainerBrush");
        SetResourceReference(BorderBrushProperty, "OutlineVariantBrush");

        var layout = new StackPanel();

        // Header bar (language label + Copy button)
        var header = new Border
        {
            Padding = new Thickness(14, 7, 10, 7)
        };
        header.SetResourceReference(BackgroundProperty, "SurfaceContainerHighBrush");

        var headerGrid = new Grid();
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _langLabel = new TextBlock
        {
            Text = _language,
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center
        };
        _langLabel.SetResourceReference(TextBlock.FontFamilyProperty, "FontPrimary");
        _langLabel.SetResourceReference(TextBlock.ForegroundProperty, "OnSurfaceVariantBrush");
        Grid.SetColumn(_langLabel, 0);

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
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center
        };
        copyText.SetResourceReference(TextBlock.FontFamilyProperty, "FontPrimary");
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
            try { Clipboard.SetText(_code); } catch { }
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

        headerGrid.Children.Add(_langLabel);
        headerGrid.Children.Add(copyBtn);
        header.Child = headerGrid;
        layout.Children.Add(header);

        // Read-only AvalonEdit surface
        _editor = new TextEditor
        {
            Text = _code,
            IsReadOnly = true,
            ShowLineNumbers = false,
            WordWrap = false,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            FontFamily = CodeFontFamily,
            FontSize = 14,
            Padding = new Thickness(14, 12, 14, 12),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        _editor.Options.EnableHyperlinks = false;
        _editor.Options.EnableEmailHyperlinks = false;
        _editor.Options.ShowEndOfLine = false;
        _editor.Options.ShowSpaces = false;
        _editor.Options.ShowTabs = false;
        _editor.Options.AllowScrollBelowDocument = false;
        _editor.SetResourceReference(Control.ForegroundProperty, "OnSurfaceBrush");
        _editor.TextArea.TextView.LinkTextForegroundBrush = Brushes.Transparent;
        _editor.PreviewMouseWheel += OnEditorPreviewMouseWheel;

        layout.Children.Add(_editor);
        Child = layout;

        ApplySyntaxHighlighting(_themeService?.IsDark ?? false);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public void UpdateCode(string? language, string code)
    {
        var normalizedLang = NormalizeLanguageLabel(language);
        var langChanged = !string.Equals(_language, normalizedLang, StringComparison.Ordinal);

        if (langChanged)
        {
            _language = normalizedLang;
            _langLabel.Text = _language;
            ApplySyntaxHighlighting(_themeService?.IsDark ?? false);
        }

        var nextCode = code ?? string.Empty;
        if (!string.Equals(_code, nextCode, StringComparison.Ordinal))
        {
            _code = nextCode;
            _editor.Text = _code;
        }
    }

    private void ApplySyntaxHighlighting(bool isDark)
    {
        _editor.SyntaxHighlighting = _language == "code"
            ? null
            : HighlightingThemes.GetDefinition(_language, isDark);
        _editor.TextArea.TextView.Redraw();
    }

    private void OnThemeChanged(bool isDark)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => ApplySyntaxHighlighting(isDark));
            return;
        }

        ApplySyntaxHighlighting(isDark);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_themeService != null && !_subscribedToTheme)
        {
            _themeService.ThemeChanged += OnThemeChanged;
            _subscribedToTheme = true;
            ApplySyntaxHighlighting(_themeService.IsDark);
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_themeService != null && _subscribedToTheme)
        {
            _themeService.ThemeChanged -= OnThemeChanged;
            _subscribedToTheme = false;
        }
    }

    private void OnEditorPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_forwardMouseWheel != null)
            _forwardMouseWheel(this, e);
    }

    private static string NormalizeLanguageLabel(string? language)
        => string.IsNullOrWhiteSpace(language) ? "code" : language.Trim().ToLowerInvariant();
}
