namespace BunBot.Services.Updates;

public sealed record AppUpdateInfo(
    string TargetVersion,
    string? ReleaseNotes,
    long PackageBytes);

public interface IAppUpdateService
{
    bool IsInstalled { get; }
    string CurrentVersion { get; }
    Task<AppUpdateInfo?> CheckForUpdatesAsync(CancellationToken ct = default);
    Task DownloadAndApplyAsync(AppUpdateInfo update, IProgress<int>? progress = null, CancellationToken ct = default);
}
