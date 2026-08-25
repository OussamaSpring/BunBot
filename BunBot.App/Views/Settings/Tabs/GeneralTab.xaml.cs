using BunBot.App.Views.Dialogs;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BunBot.App.Views.Settings.Tabs
{
    public enum ThemeOption
    {
        Light,
        Dark,
        System,
    }

    public partial class GeneralTab : UserControl
    {
        private ThemeOption _activeTheme;

        public GeneralTab()
        {
            InitializeComponent();
        }

        // ──────────────────────────────────────────────
        //  Dependency Properties
        // ──────────────────────────────────────────────

        public static readonly DependencyProperty ThemeChangedCommandProperty =
            DependencyProperty.Register(
                nameof(ThemeChangedCommand),
                typeof(ICommand),
                typeof(SettingsDialog),
                new PropertyMetadata(null)
            );
        public ICommand? ThemeChangedCommand
        {
            get => (ICommand?)GetValue(ThemeChangedCommandProperty);
            set => SetValue(ThemeChangedCommandProperty, value);
        }

        // ──────────────────────────────────────────────
        //  User Events
        // ──────────────────────────────────────────────

        private void ThemeLight_Click(object sender, MouseButtonEventArgs e) =>
            SelectTheme(ThemeOption.Light);

        private void ThemeDark_Click(object sender, MouseButtonEventArgs e) =>
            SelectTheme(ThemeOption.Dark);

        private void ThemeSystem_Click(object sender, MouseButtonEventArgs e) =>
            SelectTheme(ThemeOption.System);


        #region HelpFunctions
        private void SelectTheme(ThemeOption theme)
        {
            _activeTheme = theme;

            UpdateThemeCard(ThemeLight, theme == ThemeOption.Light);
            UpdateThemeCard(ThemeDark, theme == ThemeOption.Dark);
            UpdateThemeCard(ThemeSystem, theme == ThemeOption.System);

            string themeString = theme switch
            {
                ThemeOption.Light => "Light",
                ThemeOption.Dark => "Dark",
                _ => "System",
            };

            if (ThemeChangedCommand?.CanExecute(themeString) == true)
                ThemeChangedCommand.Execute(themeString);
        }

        private void UpdateThemeCard(Border card, bool selected)
        {
            if (selected)
            {
                card.Background = (Brush)FindResource("SurfaceContainerHighestBrush");
                card.BorderThickness = new Thickness(0);
            }
            else
            {
                card.Background = (Brush)FindResource("SurfaceBrush");
                card.BorderThickness = new Thickness(1);
                card.BorderBrush = (Brush)FindResource("OutlineVariantBrush");
            }
        }
        #endregion
    }
}
