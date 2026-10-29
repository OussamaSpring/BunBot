using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace BunBot.App.Views.UserControls
{
    public partial class Sidebar : UserControl
    {
        // Constants ------------------------------------
        private const double ExpandedWidth = 320;
        private const double CollapsedWidth = 80;

        // State  ---------------------------------------

        private bool _isCollapsed = false;

        #region Dependency Properties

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

        #endregion


        public Sidebar()
        {
            InitializeComponent();
        }

        private void HamburgerButton_Click(object sender, RoutedEventArgs e)
        {
            _isCollapsed = !_isCollapsed;
            ApplyCollapsedState(_isCollapsed);
        }


        private void ApplyCollapsedState(bool collapsed)
        {
            // Animate width ----------------------------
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

            // New chat ----------------------------
            AnimateSwapVisibility(NewChatExpanded, NewChatCollapsed, collapsed);

            // Search ----------------------------
            AnimateSwapVisibility(SearchExpanded, SearchCollapsed, collapsed);

            // Your chats label — hidden when collapsed ----------------------------
            AnimateVisibility(YourChatsLabel, !collapsed);

            // Chat list — hidden when collapsed ----------------------------
            AnimateVisibility(ChatList, !collapsed);

            // Settings ----------------------------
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
