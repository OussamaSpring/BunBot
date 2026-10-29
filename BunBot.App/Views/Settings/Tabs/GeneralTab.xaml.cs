using BunBot.App.Services;
using BunBot.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BunBot.App.Views.Settings.Tabs
{
    public partial class GeneralTab : UserControl
    {
        private SettingsViewModel? _vm;
        private ThemeService _themeService;
        public GeneralTab()
        {
            InitializeComponent();

            _vm = ServiceLocator.Get<SettingsViewModel>();
            _themeService = ServiceLocator.Get<ThemeService>();

            DataContext = _vm;

            _vm.ThemeChanged += OnThemeChanged;
            SetActiveThemeButton(_vm.SelectedTheme);
        }

        private void OnThemeChanged(string theme)
        {
            _themeService.ApplyTheme(theme);
            SetActiveThemeButton(theme);
        }


        private void SetActiveThemeButton(string theme)
        {
            var buttons = new[] { ThemeLight, ThemeDark, ThemeSystem };
            var intendedButton = theme switch
            {
                "Light" => ThemeLight,
                "Dark" => ThemeDark,
                "System" => ThemeSystem,
                _ => null
            };

            foreach (var btn in buttons)
            {
                if (btn == intendedButton)
                {
                    btn.Background = (Brush)this.FindResource("SurfaceContainerHighestBrush");
                    btn.BorderThickness = new Thickness(0);
                }
                else
                {
                    btn.Background = (Brush)this.FindResource("SurfaceContainerBrush");
                    btn.BorderThickness = new Thickness(1);
                }
            }
        }


    }
}