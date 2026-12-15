using BunBot.Services.Updates;
using System.Reflection;
using Velopack;
using Velopack.Sources;

namespace BunBot.App.Services;

public class VelopackUpdateService : IAppUpdateService
{
    private const string RepoUrl = "https://github.com/OussamaSpring/BunBot";

    private readonly UpdateManager _manager;
    private UpdateInfo? _pendingUpdate;

    public VelopackUpdateService()
    {
        var source = new GithubSource(RepoUrl, null, prerelease: true);
        _manager = new UpdateManager(source);
    }

    public bool IsInstalled => _manager.IsInstalled;

    public string CurrentVersion
    {
        get
        {
            if (_manager.IsInstalled && _manager.CurrentVersion != null)
                return _manager.CurrentVersion.ToString();

            var infoVer = Assembly.GetEntryAssembly()
                ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                ?.InformationalVersion;

            if (!string.IsNullOrWhiteSpace(infoVer))
                return infoVer.Split('+')[0];

            return Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "1.1.0";
        }
    }

    public async Task<AppUpdateInfo?> CheckForUpdatesAsync(CancellationToken ct = default)
    {
        if (!_manager.IsInstalled)
            return null;

        ct.ThrowIfCancellationRequested();
        _pendingUpdate = await _manager.CheckForUpdatesAsync();
        if (_pendingUpdate == null)
            return null;

        var target = _pendingUpdate.TargetFullRelease;
        return new AppUpdateInfo(
            target.Version.ToString(),
            string.IsNullOrWhiteSpace(target.NotesMarkdown) ? null : target.NotesMarkdown,
            target.Size);
    }

    public async Task DownloadAndApplyAsync(
        AppUpdateInfo update,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        if (!_manager.IsInstalled)
            throw new InvalidOperationException("Updates can only be installed in a packaged Velopack release.");

        if (_pendingUpdate == null || _pendingUpdate.TargetFullRelease.Version.ToString() != update.TargetVersion)
        {
            _pendingUpdate = await _manager.CheckForUpdatesAsync()
                ?? throw new InvalidOperationException("Update package is no longer available.");
        }

        await _manager.DownloadUpdatesAsync(
            _pendingUpdate,
            pct => progress?.Report(pct),
            ct);

        _manager.ApplyUpdatesAndRestart(_pendingUpdate.TargetFullRelease);
    }
}
