using BunBot.Services.Updates;
using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views.Dialogs;

public partial class UpdateAvailableDialog : UserControl
{
    private readonly AppUpdateInfo _update;
    private readonly IAppUpdateService _updateService;

    public UpdateAvailableDialog(AppUpdateInfo update, IAppUpdateService updateService)
    {
        InitializeComponent();
        _update = update;
        _updateService = updateService;

        var sizeMb = update.PackageBytes > 0
            ? $" ({update.PackageBytes / (1024.0 * 1024.0):0.0} MB)"
            : string.Empty;
        SummaryText.Text = $"BunBot v{update.TargetVersion}{sizeMb} is ready to download and install in place.";

        if (!string.IsNullOrWhiteSpace(update.ReleaseNotes))
        {
            NotesText.Text = update.ReleaseNotes;
            NotesText.Visibility = Visibility.Visible;
        }
    }

    private async void InstallBtn_Click(object sender, RoutedEventArgs e)
    {
        InstallBtn.IsEnabled = false;
        LaterBtn.IsEnabled = false;
        ProgressPanel.Visibility = Visibility.Visible;

        var progress = new Progress<int>(pct =>
        {
            DownloadBar.Value = pct;
            ProgressLabel.Text = $"Downloading update... {pct}%";
        });

        try
        {
            await _updateService.DownloadAndApplyAsync(_update, progress);
        }
        catch (Exception ex)
        {
            ProgressLabel.Text = $"Failed: {ex.Message}";
            InstallBtn.IsEnabled = true;
            LaterBtn.IsEnabled = true;
        }
    }
}
