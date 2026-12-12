using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace BunBot.App.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ToolStripMenuItem _statusItem;
    private bool _disposed;

    public event Action? RestoreRequested;
    public event Action? ExitRequested;

    public TrayService()
    {
        _statusItem = new Forms.ToolStripMenuItem("Idle") { Enabled = false };

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open BunBot", null, (_, _) => RestoreRequested?.Invoke());
        menu.Items.Add(_statusItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitRequested?.Invoke());

        _notifyIcon = new Forms.NotifyIcon
        {
            Text = "BunBot",
            Icon = LoadAppIcon(),
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => RestoreRequested?.Invoke();
    }

    public void UpdateStatus(string? summary)
    {
        if (_disposed) return;

        var text = string.IsNullOrWhiteSpace(summary) ? "Idle" : summary;
        _statusItem.Text = text.Length > 63 ? text[..60] + "..." : text;
        _notifyIcon.Text = string.IsNullOrWhiteSpace(summary)
            ? "BunBot"
            : (summary.Length > 63 ? summary[..60] + "..." : summary);
    }

    public void ShowBalloon(string title, string message)
    {
        if (_disposed) return;
        _notifyIcon.ShowBalloonTip(3000, title, message, Forms.ToolTipIcon.Info);
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var streamInfo = Application.GetResourceStream(
                new Uri("pack://application:,,,/Assets/Images/Icon.ico"));
            if (streamInfo != null)
                return new Icon(streamInfo.Stream);
        }
        catch
        {
            // Fall back to executable icon
        }

        return Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
