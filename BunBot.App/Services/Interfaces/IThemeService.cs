namespace BunBot.App.Services.Interfaces
{
    public interface IThemeService
    {
        bool IsDark { get; }
        event Action<bool>? ThemeChanged;

        void ApplySavedTheme();
        void ApplyTheme(string theme);
    }
}
