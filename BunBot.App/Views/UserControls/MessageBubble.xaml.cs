using BunBot.App.Rendering;
using BunBot.App.Services.Interfaces;
using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace BunBot.App.Views.UserControls;

public partial class MessageBubble : UserControl
{
    private readonly DispatcherTimer _renderThrottleTimer;
    private readonly StreamingBlockRenderer _blockRenderer;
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

        var themeService = App.Services?.GetService(typeof(IThemeService)) as IThemeService;
        _blockRenderer = new StreamingBlockRenderer(ContentHost, themeService, ForwardMouseWheelToParent);

        _renderThrottleTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(55)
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
            _blockRenderer.Clear();
            ThinkingText.Visibility = IsStreaming ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        ThinkingText.Visibility = Visibility.Collapsed;

        try
        {
            _blockRenderer.Render(text, IsStreaming);
        }
        catch
        {
            // Safe plain-text fallback so malformed Markdown/LaTeX never breaks rendering
            _blockRenderer.Clear();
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
