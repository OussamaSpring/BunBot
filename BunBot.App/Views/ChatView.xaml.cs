using BunBot.ViewModels;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views;

public partial class ChatView : UserControl
{
    private ChatViewModel? _vm;

    public ChatView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => ScrollToBottom();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm != null)
            _vm.Messages.CollectionChanged -= OnMessagesCollectionChanged;

        _vm = e.NewValue as ChatViewModel;
        if (_vm != null)
            _vm.Messages.CollectionChanged += OnMessagesCollectionChanged;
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
