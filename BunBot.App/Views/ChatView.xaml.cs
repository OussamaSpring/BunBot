using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views;

public partial class ChatView : UserControl
{
    private INotifyCollectionChanged? _subscribedCollection;

    public ChatView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => ScrollToBottom();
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
    }

    private void OnMessagesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(ScrollToBottom);
    }

    public void ScrollToBottom()
    {
        MessagesScrollViewer.ScrollToEnd();
    }
}
