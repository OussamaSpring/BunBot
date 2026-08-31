using BunBot.App.Controls;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BunBot.App.Views.Settings
{
    public partial class SettingsWindow : Window
    {
        // ──────────────────────────────────────────────
        //  M3 animation: 400ms, cubic-bezier(0.2, 0, 0, 1)
        // ──────────────────────────────────────────────
        private const double Duration = 0.4;
        private static readonly KeySpline M3 = new(0.2, 0, 0, 1);

        // Which nav item is selected
        private RippleButton? _activeNavButton;

        // ──────────────────────────────────────────────
        //  Constructor
        // ──────────────────────────────────────────────
        public SettingsWindow()
        {
            InitializeComponent();
            Loaded += (_, _) =>
            {
                AnimateOpen();
                SelectTab(NavGeneral);
            };
        }

        // ──────────────────────────────────────────────
        //  Open / Close animations
        // ──────────────────────────────────────────────
        private void AnimateOpen()
        {
            var card = (Border)Content;

            // Fade in
            card.BeginAnimation(OpacityProperty, Anim(0, 1));

            // Slide up
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, Anim(24, 0));
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var card = (Border)Content;
            var fade = Anim(1, 0);
            var slide = Anim(0, 24);

            fade.Completed += (_, _) =>
            {
                // Notify MainWindow to hide scrim
                RaiseEvent(new RoutedEventArgs(ClosingAnimationCompleteEvent));
                Close();
            };

            card.BeginAnimation(OpacityProperty, fade);
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        // ──────────────────────────────────────────────
        //  Custom routed event — MainWindow listens to
        //  this to fade out the scrim at the right time
        // ──────────────────────────────────────────────
        public static readonly RoutedEvent ClosingAnimationCompleteEvent =
            EventManager.RegisterRoutedEvent(
                "ClosingAnimationComplete",
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(SettingsWindow));

        public event RoutedEventHandler ClosingAnimationComplete
        {
            add => AddHandler(ClosingAnimationCompleteEvent, value);
            remove => RemoveHandler(ClosingAnimationCompleteEvent, value);
        }

        // ──────────────────────────────────────────────
        //  Tab navigation
        // ──────────────────────────────────────────────
        private void NavGeneral_Click(object sender, RoutedEventArgs e)
            => SelectTab(NavGeneral);

        private void NavModels_Click(object sender, RoutedEventArgs e)
            => SelectTab(NavModels);

        private void NavData_Click(object sender, RoutedEventArgs e)
            => SelectTab(NavData);

        private void NavAbout_Click(object sender, RoutedEventArgs e)
            => SelectTab(NavAbout);

        private void SelectTab(RippleButton navBtn)
        {
            if (_activeNavButton != null)
                _activeNavButton.IsToggled = false;

            navBtn.IsToggled = true;
            _activeNavButton = navBtn;

            TabGeneral.Visibility = navBtn == NavGeneral ? Visibility.Visible : Visibility.Collapsed;
            TabModels.Visibility = navBtn == NavModels ? Visibility.Visible : Visibility.Collapsed;
            TabData.Visibility = navBtn == NavData ? Visibility.Visible : Visibility.Collapsed;
            TabAbout.Visibility = navBtn == NavAbout ? Visibility.Visible : Visibility.Collapsed;

        }

        // Sub-page navigation
        // Called by ModelsTab via events
        private void TabModels_InstalledRequested(object sender, RoutedEventArgs e)
            => OpenSubPage(PageInstalled, (TranslateTransform?)PageInstalled.RenderTransform ?? new TranslateTransform(), "Installed models");

        private void TabModels_DownloadRequested(object sender, RoutedEventArgs e)
            => OpenSubPage(PageDownload, (TranslateTransform?)PageDownload.RenderTransform ?? new TranslateTransform(), "Download models");

        private void OpenSubPage(UIElement page, TranslateTransform translate, string title)
        {
            // Switch heading
            TitleText.Visibility = Visibility.Collapsed;
            SubPageHeader.Visibility = Visibility.Visible;
            SubPageTitle.Text = title;

            // Collapse left nav
            NavPanel.Visibility = Visibility.Collapsed;
            NavColumn.Width = new GridLength(0);

            // Remove the gap between nav and content
            ContentGrid.ColumnDefinitions[1].Width = new GridLength(0);

            // Slide in
            page.Visibility = Visibility.Visible;
            translate.BeginAnimation(TranslateTransform.XProperty, Anim(600, 0));
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            // Slide out whichever sub-page is visible
            if (PageInstalled.Visibility == Visibility.Visible)
                CloseSubPage(PageInstalled, (TranslateTransform?)PageInstalled.RenderTransform ?? new TranslateTransform());

            else if (PageDownload.Visibility == Visibility.Visible)
                CloseSubPage(PageDownload, (TranslateTransform?)PageDownload.RenderTransform ?? new TranslateTransform());

            // Restore heading
            TitleText.Visibility = Visibility.Visible;
            SubPageHeader.Visibility = Visibility.Collapsed;

            // Restore nav
            NavPanel.Visibility = Visibility.Visible;
            NavColumn.Width = new GridLength(176);
        }

        private void CloseSubPage(UIElement page, TranslateTransform translate)
        {
            var anim = Anim(0, 600);
            anim.Completed += (_, _) => page.Visibility = Visibility.Collapsed;
            translate.BeginAnimation(TranslateTransform.XProperty, anim);

            // Restore the gap between nav and content
            ContentGrid.ColumnDefinitions[1].Width = new GridLength(32);
        }

        //  Animation factory
        private static DoubleAnimationUsingKeyFrames Anim(double from, double to)
        {
            var a = new DoubleAnimationUsingKeyFrames();
            a.KeyFrames.Add(new SplineDoubleKeyFrame(
                from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            a.KeyFrames.Add(new SplineDoubleKeyFrame(
                to,
                KeyTime.FromTimeSpan(TimeSpan.FromSeconds(Duration)),
                M3));
            return a;
        }
    }
}
