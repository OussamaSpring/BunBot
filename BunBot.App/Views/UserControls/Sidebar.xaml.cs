using BunBot.Models;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BunBot.App.Views.UserControls
{
    public partial class Sidebar : UserControl
    {
        private const double ExpandedWidth = 320;
        private const double CollapsedWidth = 80;
        private const double OverlayWidth = 280;

        private bool _isCollapsed = false;

        public event Action? CloseDrawerRequested;

        #region Dependency Properties

        public static readonly DependencyProperty ChatsProperty =
            DependencyProperty.Register(nameof(Chats), typeof(ObservableCollection<Chat>),
                typeof(Sidebar), new PropertyMetadata(null));

        public ObservableCollection<Chat> Chats
        {
            get => (ObservableCollection<Chat>)GetValue(ChatsProperty);
            set => SetValue(ChatsProperty, value);
        }

        public static readonly DependencyProperty SelectedChatProperty =
            DependencyProperty.Register(nameof(SelectedChat), typeof(Chat),
                typeof(Sidebar), new PropertyMetadata(null, OnSelectedChatChanged));

        public Chat? SelectedChat
        {
            get => (Chat?)GetValue(SelectedChatProperty);
            set => SetValue(SelectedChatProperty, value);
        }

        public static readonly DependencyProperty IsOverlayModeProperty =
            DependencyProperty.Register(nameof(IsOverlayMode), typeof(bool),
                typeof(Sidebar), new PropertyMetadata(false, OnIsOverlayModeChanged));

        public bool IsOverlayMode
        {
            get => (bool)GetValue(IsOverlayModeProperty);
            set => SetValue(IsOverlayModeProperty, value);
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

        public static readonly DependencyProperty SelectChatCommandProperty =
            DependencyProperty.Register(nameof(SelectChatCommand), typeof(ICommand),
                typeof(Sidebar), new PropertyMetadata(null));

        public ICommand? SelectChatCommand
        {
            get => (ICommand?)GetValue(SelectChatCommandProperty);
            set => SetValue(SelectChatCommandProperty, value);
        }

        public static readonly DependencyProperty RenameChatCommandProperty =
            DependencyProperty.Register(nameof(RenameChatCommand), typeof(ICommand),
                typeof(Sidebar), new PropertyMetadata(null));

        public ICommand? RenameChatCommand
        {
            get => (ICommand?)GetValue(RenameChatCommandProperty);
            set => SetValue(RenameChatCommandProperty, value);
        }

        public static readonly DependencyProperty DeleteChatCommandProperty =
            DependencyProperty.Register(nameof(DeleteChatCommand), typeof(ICommand),
                typeof(Sidebar), new PropertyMetadata(null));

        public ICommand? DeleteChatCommand
        {
            get => (ICommand?)GetValue(DeleteChatCommandProperty);
            set => SetValue(DeleteChatCommandProperty, value);
        }

        #endregion


        public Sidebar()
        {
            InitializeComponent();
        }

        private static void OnIsOverlayModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var sidebar = (Sidebar)d;
            bool overlay = (bool)e.NewValue;
            if (overlay)
            {
                sidebar._isCollapsed = false;
                sidebar.BeginAnimation(WidthProperty, null);
                sidebar.Width = OverlayWidth;
                sidebar.ApplyCollapsedState(false, animate: false);
            }
            else
            {
                sidebar.BeginAnimation(WidthProperty, null);
                sidebar.Width = sidebar._isCollapsed ? CollapsedWidth : ExpandedWidth;
            }
        }

        private static void OnSelectedChatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var sidebar = (Sidebar)d;
            sidebar.Dispatcher.BeginInvoke(sidebar.SyncSelectedItemHighlight);
        }

        private void SyncSelectedItemHighlight()
        {
            var selectedId = SelectedChat?.Id;
            for (int i = 0; i < ChatList.Items.Count; i++)
            {
                if (ChatList.ItemContainerGenerator.ContainerFromIndex(i) is ContentPresenter cp &&
                    VisualTreeHelper.GetChildrenCount(cp) > 0 &&
                    VisualTreeHelper.GetChild(cp, 0) is ChatListItem item)
                {
                    item.IsSelected = !string.IsNullOrEmpty(selectedId) && item.ChatId == selectedId;
                }
            }
        }

        private void HamburgerButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsOverlayMode)
            {
                CloseDrawerRequested?.Invoke();
                return;
            }

            _isCollapsed = !_isCollapsed;
            ApplyCollapsedState(_isCollapsed, animate: true);
        }


        private void ApplyCollapsedState(bool collapsed, bool animate = true)
        {
            if (animate)
                AnimateWidth(collapsed ? CollapsedWidth : ExpandedWidth);

            // Logo ----------------------------

            if (collapsed)
            {
                HeaderGrid.ColumnDefinitions[0].Width = new GridLength(0);
                HeaderGrid.ColumnDefinitions[1].Width = new GridLength();
                HeaderGrid.ColumnDefinitions[2].Width = GridLength.Auto;
            }
            else
            {
                HeaderGrid.ColumnDefinitions[0].Width = GridLength.Auto;
                HeaderGrid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
                HeaderGrid.ColumnDefinitions[2].Width = GridLength.Auto;
            }

            AnimateSwapVisibility(LogoExpanded, LogoCollapsed, collapsed);
            AnimateSwapVisibility(NewChatExpanded, NewChatCollapsed, collapsed);
            AnimateSwapVisibility(SearchExpanded, SearchCollapsed, collapsed);
            AnimateVisibility(YourChatsLabel, !collapsed);
            AnimateVisibility(ChatList, !collapsed);
            AnimateSwapVisibility(SettingsExpanded, SettingsCollapsed, collapsed);
        }

        #region Animation helpers

        private static readonly TimeSpan AnimationDuration = TimeSpan.FromMilliseconds(350);

        private static KeySpline CreateKeySpline() => new KeySpline(0.2, 0, 0, 1);

        private void AnimateWidth(double to)
        {
            var frames = new DoubleAnimationUsingKeyFrames { Duration = new Duration(AnimationDuration) };
            frames.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromTimeSpan(AnimationDuration), CreateKeySpline()));
            BeginAnimation(WidthProperty, frames);
        }

        private void AnimateVisibility(UIElement element, bool show)
        {
            if (element == null) return;

            if (show)
            {
                element.Visibility = Visibility.Visible;
                var showAnim = new DoubleAnimationUsingKeyFrames { Duration = new Duration(AnimationDuration) };
                showAnim.KeyFrames.Add(new SplineDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(AnimationDuration), CreateKeySpline()));
                // ensure starting opacity
                element.Opacity = 0.0;
                element.BeginAnimation(UIElement.OpacityProperty, showAnim);
            }
            else
            {
                var hideAnim = new DoubleAnimationUsingKeyFrames { Duration = new Duration(AnimationDuration) };
                hideAnim.KeyFrames.Add(new SplineDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(AnimationDuration), CreateKeySpline()));
                hideAnim.Completed += (s, e) =>
                {
                    element.Visibility = Visibility.Collapsed;
                    element.Opacity = 0.0;
                };
                element.BeginAnimation(UIElement.OpacityProperty, hideAnim);
            }
        }

        private void AnimateSwapVisibility(UIElement expandedElement, UIElement collapsedElement, bool collapsed)
        {
            if (expandedElement == null || collapsedElement == null) return;

            if (collapsed)
            {
                // show collapsedElement, hide expandedElement
                AnimateVisibility(collapsedElement, true);
                AnimateVisibility(expandedElement, false);
            }
            else
            {
                // show expandedElement, hide collapsedElement
                AnimateVisibility(expandedElement, true);
                AnimateVisibility(collapsedElement, false);
            }
        }

        #endregion
    }
}
