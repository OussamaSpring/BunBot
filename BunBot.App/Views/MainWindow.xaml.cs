using BunBot.App.Views.Settings;
using BunBot.ViewModels;
using System.Windows;
using System.Windows.Media.Animation;

namespace BunBot.App.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _mainViewModel;

        public MainWindow()
        {
            InitializeComponent();

            _mainViewModel = ServiceLocator.Get<MainViewModel>();
            DataContext = _mainViewModel;

            _mainViewModel.SettingsWindowRequested += OpenSettingsWindow;
            Loaded += async (_, _) => await _mainViewModel.InitializeAsync();
        }

        private void OpenSettingsWindow()
        {
            ShowScrim();

            var settingsWindow = new SettingsWindow(isCompact: ActualWidth < 800)
            {
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.Manual
            };

            void OnMainBoundsChanged(object? sender, EventArgs e)
            {
                settingsWindow.SetCompactMode(ActualWidth < 800);
                CenterSettingsWindow(settingsWindow);
            }

            SizeChanged += OnMainBoundsChanged;
            LocationChanged += OnMainBoundsChanged;

            settingsWindow.ClosingAnimationComplete += (_, _) => HideScrim();
            settingsWindow.Closed += (_, _) =>
            {
                SizeChanged -= OnMainBoundsChanged;
                LocationChanged -= OnMainBoundsChanged;
                HideScrim();
                _mainViewModel.NotifySettingsClosed();
            };

            CenterSettingsWindow(settingsWindow);
            settingsWindow.Show();
        }

        private void CenterSettingsWindow(SettingsWindow settingsWindow)
        {
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget == null)
                return;

            var screenCenter = PointToScreen(new Point(ActualWidth / 2.0, ActualHeight / 2.0));
            var dipCenter = source.CompositionTarget.TransformFromDevice.Transform(screenCenter);

            settingsWindow.Left = dipCenter.X - (settingsWindow.Width / 2.0);
            settingsWindow.Top = dipCenter.Y - (settingsWindow.Height / 2.0);
        }

        private void ShowScrim()
        {
            ScrimOverlay.Visibility = Visibility.Visible;
            var anim = new DoubleAnimation(0, 0.32, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            ScrimOverlay.BeginAnimation(OpacityProperty, anim);
        }

        private void HideScrim()
        {
            if (ScrimOverlay.Visibility != Visibility.Visible)
                return;

            var anim = new DoubleAnimation(ScrimOverlay.Opacity, 0, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            anim.Completed += (_, _) => ScrimOverlay.Visibility = Visibility.Collapsed;
            ScrimOverlay.BeginAnimation(OpacityProperty, anim);
        }
    }
}