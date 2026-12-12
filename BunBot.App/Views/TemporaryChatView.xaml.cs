using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views;

public partial class TemporaryChatView : UserControl
{
    private INotifyCollectionChanged? _subscribedCollection;

    public TemporaryChatView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_subscribedCollection != null)
            _subscribedCollection.CollectionChanged -= OnMessagesCollectionChanged;

        if (MessagesItemsControl.ItemsSource is INotifyCollectionChanged collection)
        {
            _subscribedCollection = collection;
            _subscribedCollection.CollectionChanged += OnMessagesCollectionChanged;
        }

        UpdateViewState();
    }

    private void OnMessagesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateViewState();
        Dispatcher.BeginInvoke(() => MessagesScrollViewer.ScrollToEnd());
    }

    private void UpdateViewState()
    {
        bool hasMessages = MessagesItemsControl.Items.Count > 0;
        EmptyState.Visibility = hasMessages ? Visibility.Collapsed : Visibility.Visible;
        ActiveState.Visibility = hasMessages ? Visibility.Visible : Visibility.Collapsed;
    }
}
