using BunBot.Data.Repositories.Interfaces;
using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Media;

namespace BunBot.App.Services;

public class ThemeService
{
    private readonly ISettingsRepository _settingsRepository;
    private readonly PaletteHelper _paletteHelper = new();

    public ThemeService(ISettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
    }

    public void ApplySavedTheme()
    {
        var theme = _settingsRepository.GetValueAsync("Theme").GetAwaiter().GetResult();
        ApplyTheme(theme ?? "System");
    }

    public void ApplyTheme(string theme)
    {
        var isDark = theme switch
        {
            "Dark" => true,
            "Light" => false,
            _ => IsSystemDark()
        };

        // Tell MaterialDesign to switch base theme
        var mdTheme = _paletteHelper.GetTheme();
        mdTheme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);

        // Primary color from your tokens
        var primary = isDark
            ? (Color)Application.Current.Resources["DarkPrimary"]
            : (Color)Application.Current.Resources["LightPrimary"];

        mdTheme.SetPrimaryColor(primary);
        mdTheme.SetSecondaryColor(primary);
        _paletteHelper.SetTheme(mdTheme);

        // Swap your semantic brushes
        SwapSemanticBrushes(isDark);

        _ = _settingsRepository.SetValueAsync("Theme", theme);
    }

    private void SwapSemanticBrushes(bool isDark)
    {
        var res = Application.Current.Resources;
        var prefix = isDark ? "Dark" : "Light";

        void Swap(string semanticKey, string tokenKey)
        {
            var color = (Color)res[$"{prefix}{tokenKey}"];
            var existingBrush = res[semanticKey] as SolidColorBrush;
            if (existingBrush is not null && !existingBrush.IsFrozen)
            {
                existingBrush.Color = color;
            }
            else
            {
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                res[semanticKey] = brush;
            }
        }

        Swap("PrimaryBrush", "Primary");
        Swap("OnPrimaryBrush", "OnPrimary");
        Swap("PrimaryContainerBrush", "PrimaryContainer");
        Swap("OnPrimaryContainerBrush", "OnPrimaryContainer");
        Swap("SecondaryBrush", "Secondary");
        Swap("OnSecondaryBrush", "OnSecondary");
        Swap("SecondaryContainerBrush", "SecondaryContainer");
        Swap("OnSecondaryContainerBrush", "OnSecondaryContainer");
        Swap("TertiaryBrush", "Tertiary");
        Swap("OnTertiaryBrush", "OnTertiary");
        Swap("TertiaryContainerBrush", "TertiaryContainer");
        Swap("OnTertiaryContainerBrush", "OnTertiaryContainer");
        Swap("ErrorBrush", "Error");
        Swap("OnErrorBrush", "OnError");
        Swap("ErrorContainerBrush", "ErrorContainer");
        Swap("OnErrorContainerBrush", "OnErrorContainer");
        Swap("BackgroundBrush", "Background");
        Swap("OnBackgroundBrush", "OnBackground");
        Swap("SurfaceBrush", "Surface");
        Swap("OnSurfaceBrush", "OnSurface");
        Swap("SurfaceVariantBrush", "SurfaceVariant");
        Swap("OnSurfaceVariantBrush", "OnSurfaceVariant");
        Swap("SurfaceTintBrush", "SurfaceTint");
        Swap("SurfaceDimBrush", "SurfaceDim");
        Swap("SurfaceBrightBrush", "SurfaceBright");
        Swap("SurfaceContainerLowestBrush", "SurfaceContainerLowest");
        Swap("SurfaceContainerLowBrush", "SurfaceContainerLow");
        Swap("SurfaceContainerBrush", "SurfaceContainer");
        Swap("SurfaceContainerHighBrush", "SurfaceContainerHigh");
        Swap("SurfaceContainerHighestBrush", "SurfaceContainerHighest");
        Swap("OutlineBrush", "Outline");
        Swap("OutlineVariantBrush", "OutlineVariant");
        Swap("InverseSurfaceBrush", "InverseSurface");
        Swap("InverseOnSurfaceBrush", "InverseOnSurface");
        Swap("InversePrimaryBrush", "InversePrimary");
        Swap("PrimaryFixedBrush", "PrimaryFixed");
        Swap("OnPrimaryFixedBrush", "OnPrimaryFixed");
        Swap("PrimaryFixedDimBrush", "PrimaryFixedDim");
        Swap("OnPrimaryFixedVariantBrush", "OnPrimaryFixedVariant");
        Swap("SecondaryFixedBrush", "SecondaryFixed");
        Swap("OnSecondaryFixedBrush", "OnSecondaryFixed");
        Swap("SecondaryFixedDimBrush", "SecondaryFixedDim");
        Swap("OnSecondaryFixedVariantBrush", "OnSecondaryFixedVariant");
        Swap("TertiaryFixedBrush", "TertiaryFixed");
        Swap("OnTertiaryFixedBrush", "OnTertiaryFixed");
        Swap("TertiaryFixedDimBrush", "TertiaryFixedDim");
        Swap("OnTertiaryFixedVariantBrush", "OnTertiaryFixedVariant");
    }

    private static bool IsSystemDark()
    {
        try
        {
            var key = Microsoft.Win32.Registry.CurrentUser
                .OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            return val is int i && i == 0;
        }
        catch { return false; }
    }
}