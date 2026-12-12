using BunBot.App.Views.Settings;
using BunBot.ViewModels;
using System.Windows;

namespace BunBot.App.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainViewModel _mainViewModel;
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
            var settingsWindow = new SettingsWindow
            {
                Owner = this
            };
            settingsWindow.Closed += (_, _) => _mainViewModel.NotifySettingsClosed();
            settingsWindow.Show();
        }
    }
}