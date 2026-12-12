using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BunBot.App.Views.UserControls
{
    public partial class ChatListItem : UserControl
    {
        // ──────────────────────────────────────────────
        //  Dependency Properties
        // ──────────────────────────────────────────────

        public static readonly DependencyProperty ChatIdProperty =
            DependencyProperty.Register(nameof(ChatId), typeof(string),
                typeof(ChatListItem), new PropertyMetadata(string.Empty));

        public string ChatId
        {
            get => (string)GetValue(ChatIdProperty);
            set => SetValue(ChatIdProperty, value);
        }

        public static readonly DependencyProperty ChatNameProperty =
            DependencyProperty.Register(nameof(ChatName), typeof(string),
                typeof(ChatListItem), new PropertyMetadata(string.Empty));

        public string ChatName
        {
            get => (string)GetValue(ChatNameProperty);
            set => SetValue(ChatNameProperty, value);
        }

        public static readonly DependencyProperty SelectCommandProperty =
            DependencyProperty.Register(nameof(SelectCommand), typeof(ICommand),
                typeof(ChatListItem), new PropertyMetadata(null));

        public ICommand? SelectCommand
        {
            get => (ICommand?)GetValue(SelectCommandProperty);
            set => SetValue(SelectCommandProperty, value);
        }

        public static readonly DependencyProperty CommandParameterProperty =
            DependencyProperty.Register(nameof(CommandParameter), typeof(object),
                typeof(ChatListItem), new PropertyMetadata(null));

        public object? CommandParameter
        {
            get => GetValue(CommandParameterProperty);
            set => SetValue(CommandParameterProperty, value);
        }

        public static readonly DependencyProperty IsSelectedProperty =
            DependencyProperty.Register(nameof(IsSelected), typeof(bool),
                typeof(ChatListItem), new PropertyMetadata(false, OnIsSelectedChanged));

        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        public static readonly DependencyProperty RenameCommandProperty =
            DependencyProperty.Register(nameof(RenameCommand), typeof(ICommand),
                typeof(ChatListItem), new PropertyMetadata(null));

        public ICommand? RenameCommand
        {
            get => (ICommand?)GetValue(RenameCommandProperty);
            set => SetValue(RenameCommandProperty, value);
        }

        public static readonly DependencyProperty DeleteCommandProperty =
            DependencyProperty.Register(nameof(DeleteCommand), typeof(ICommand),
                typeof(ChatListItem), new PropertyMetadata(null));

        public ICommand? DeleteCommand
        {
            get => (ICommand?)GetValue(DeleteCommandProperty);
            set => SetValue(DeleteCommandProperty, value);
        }

        // ──────────────────────────────────────────────
        //  Constructor
        // ──────────────────────────────────────────────
        public ChatListItem()
        {
            InitializeComponent();
        }

        // ──────────────────────────────────────────────
        //  Hover
        // ──────────────────────────────────────────────
        private void Item_MouseEnter(object sender, MouseEventArgs e)
        {
            HoverBackground.Opacity = 1;
            MoreButton.Visibility = Visibility.Visible;
        }

        private void Item_MouseLeave(object sender, MouseEventArgs e)
        {
            // Keep highlight if selected
            HoverBackground.Opacity = IsSelected ? 1 : 0;
            MoreButton.Visibility = Visibility.Collapsed;
        }

        // ──────────────────────────────────────────────
        //  Selected state
        // ──────────────────────────────────────────────
        private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var item = (ChatListItem)d;
            item.HoverBackground.Opacity = (bool)e.NewValue ? 1 : 0;
        }

        private void Item_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (RenameBox.Visibility == Visibility.Visible)
                return;

            var param = CommandParameter ?? this;
            if (SelectCommand?.CanExecute(param) == true)
                SelectCommand.Execute(param);
        }

        // ──────────────────────────────────────────────
        //  3-dots menu
        // ──────────────────────────────────────────────
        private void MoreButton_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            ContextPopup.IsOpen = true;
        }

        private void ContextOption_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is Border b)
                b.Background = (Brush)FindResource("SurfaceContainerHighBrush");
        }

        private void ContextOption_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is Border b)
                b.Background = Brushes.Transparent;
        }

        // ──────────────────────────────────────────────
        //  Rename — switch to inline TextBox
        // ──────────────────────────────────────────────
        private void RenameOption_Click(object sender, MouseButtonEventArgs e)
        {
            ContextPopup.IsOpen = false;
            StartRename();
        }

        private void StartRename()
        {
            ChatNameText.Visibility = Visibility.Collapsed;
            RenameBox.Visibility = Visibility.Visible;
            RenameBox.Text = ChatName;
            RenameBox.Focus();
            RenameBox.SelectAll();
        }

        private void CommitRename()
        {
            string newName = RenameBox.Text.Trim();

            if (!string.IsNullOrEmpty(newName) && newName != ChatName)
            {
                ChatName = newName;

                object param = string.IsNullOrEmpty(ChatId) ? newName : (ChatId, newName);
                if (RenameCommand?.CanExecute(param) == true)
                    RenameCommand.Execute(param);
            }

            EndRename();
        }

        private void CancelRename()
        {
            EndRename();
        }

        private void EndRename()
        {
            RenameBox.Visibility = Visibility.Collapsed;
            ChatNameText.Visibility = Visibility.Visible;
        }

        private void RenameBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { e.Handled = true; CommitRename(); }
            if (e.Key == Key.Escape) { e.Handled = true; CancelRename(); }
        }

        private void RenameBox_LostFocus(object sender, RoutedEventArgs e)
        {
            // Commit whatever is there when focus leaves
            CommitRename();
        }

        // ──────────────────────────────────────────────
        //  Delete
        // ──────────────────────────────────────────────
        private void DeleteOption_Click(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            ContextPopup.IsOpen = false;

            object? param = string.IsNullOrEmpty(ChatId) ? CommandParameter : ChatId;
            if (DeleteCommand?.CanExecute(param) == true)
                DeleteCommand.Execute(param);
        }
    }
}
