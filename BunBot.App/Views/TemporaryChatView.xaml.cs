using BunBot.ViewModels;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views;

public partial class TemporaryChatView : UserControl
{
    private ChatViewModel? _vm;

    public TemporaryChatView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => UpdateViewState();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm != null)
            _vm.Messages.CollectionChanged -= OnMessagesCollectionChanged;

        _vm = e.NewValue as ChatViewModel;
        if (_vm != null)
            _vm.Messages.CollectionChanged += OnMessagesCollectionChanged;

        UpdateViewState();
    }

    private void OnMessagesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateViewState();
        Dispatcher.BeginInvoke(() => MessagesScrollViewer.ScrollToEnd());
    }

    private void UpdateViewState()
    {
        bool hasMessages = (_vm?.Messages.Count ?? 0) > 0;
        EmptyState.Visibility = hasMessages ? Visibility.Collapsed : Visibility.Visible;
        ActiveState.Visibility = hasMessages ? Visibility.Visible : Visibility.Collapsed;
    }
}
