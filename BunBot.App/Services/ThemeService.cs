using BunBot.App.Services.Interfaces;
using BunBot.Data.Repositories.Interfaces;
using System.Windows;
using System.Windows.Media;

namespace BunBot.App.Services;

public class ThemeService : IThemeService
{
    private readonly ISettingsRepository _settingsRepository;
    private bool _isDark;

    public bool IsDark => _isDark;
    public event Action<bool>? ThemeChanged;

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

        _isDark = isDark;

        // Swap your semantic brushes
        SwapSemanticBrushes(isDark);
        ThemeChanged?.Invoke(isDark);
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