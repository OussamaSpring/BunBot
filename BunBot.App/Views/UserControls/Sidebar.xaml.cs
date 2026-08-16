using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BunBot.App.Views.UserControls
{
    public partial class Sidebar : UserControl
    {
        // ──────────────────────────────────────────────
        //  Constants
        // ──────────────────────────────────────────────
        private const double ExpandedWidth = 320;
        private const double CollapsedWidth = 80;

        // ──────────────────────────────────────────────
        //  State
        // ──────────────────────────────────────────────
        private bool _isCollapsed = false;

        // ──────────────────────────────────────────────
        //  Dependency Properties
        // ──────────────────────────────────────────────

        public static readonly DependencyProperty ChatsProperty =
            DependencyProperty.Register(nameof(Chats), typeof(ObservableCollection<ChatListItemViewModel>),
                typeof(Sidebar), new PropertyMetadata(null));

        public ObservableCollection<ChatListItemViewModel> Chats
        {
            get => (ObservableCollection<ChatListItemViewModel>)GetValue(ChatsProperty);
            set => SetValue(ChatsProperty, value);
        }

        public static readonly DependencyProperty NewChatCommandProperty =
            DependencyProperty.Register(nameof(NewChatCommand), typeof(ICommand),
                typeof(Sidebar), new PropertyMetadata(null));

        public ICommand? NewChatCommand
        {
            get => (ICommand?)GetValue(NewChatCommandProperty);
            set => SetValue(NewChatCommandProperty, value);
        }

        public static readonly DependencyProperty SearchCommandProperty =
            DependencyProperty.Register(nameof(SearchCommand), typeof(ICommand),
                typeof(Sidebar), new PropertyMetadata(null));

        public ICommand? SearchCommand
        {
            get => (ICommand?)GetValue(SearchCommandProperty);
            set => SetValue(SearchCommandProperty, value);
        }

        public static readonly DependencyProperty SettingsCommandProperty =
            DependencyProperty.Register(nameof(SettingsCommand), typeof(ICommand),
                typeof(Sidebar), new PropertyMetadata(null));

        public ICommand? SettingsCommand
        {
            get => (ICommand?)GetValue(SettingsCommandProperty);
            set => SetValue(SettingsCommandProperty, value);
        }

        // ──────────────────────────────────────────────
        //  Constructor
        // ──────────────────────────────────────────────
        public Sidebar()
        {
            InitializeComponent();
        }

        // ──────────────────────────────────────────────
        //  Hamburger toggle
        // ──────────────────────────────────────────────
        private void HamburgerButton_Click(object sender, RoutedEventArgs e)
        {
            _isCollapsed = !_isCollapsed;
            ApplyCollapsedState(_isCollapsed);
        }

        private void ApplyCollapsedState(bool collapsed)
        {
            Width = collapsed ? CollapsedWidth : ExpandedWidth;

            // Logo
            LogoExpanded.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            LogoCollapsed.Visibility = collapsed ? Visibility.Visible : Visibility.Collapsed;

            // New chat
            NewChatExpanded.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            NewChatCollapsed.Visibility = collapsed ? Visibility.Visible : Visibility.Collapsed;

            // Search
            SearchExpanded.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            SearchCollapsed.Visibility = collapsed ? Visibility.Visible : Visibility.Collapsed;

            // Your chats label — hidden when collapsed
            YourChatsLabel.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;

            // Chat list — hidden when collapsed
            ChatList.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;

            // Settings
            SettingsExpanded.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            SettingsCollapsed.Visibility = collapsed ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    // ──────────────────────────────────────────────
    //  ViewModel class for a single chat list item
    //  Place this in your ViewModels folder if preferred
    // ──────────────────────────────────────────────
    public class ChatListItemViewModel
    {
        public string Name { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
        public ICommand? RenameCommand { get; set; }
        public ICommand? DeleteCommand { get; set; }
    }
}
