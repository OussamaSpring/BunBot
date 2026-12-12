using BunBot.Models;
using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views.UserControls;

public partial class SearchPopup : UserControl
{
    public event Action? CloseRequested;
    public event Action<Chat>? ChatSelected;

    public SearchPopup()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                QueryBox.Focus();
                QueryBox.SelectAll();
            }
        };
    }

    private void QueryBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        PlaceholderText.Visibility = string.IsNullOrEmpty(QueryBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
        => CloseRequested?.Invoke();

    private void ClearOrClose_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(QueryBox.Text))
            QueryBox.Text = string.Empty;
        else
            CloseRequested?.Invoke();
    }

    private void ResultsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResultsList.SelectedItem is not Chat chat)
            return;

        ResultsList.SelectedItem = null;
        ChatSelected?.Invoke(chat);
        CloseRequested?.Invoke();
    }
}
