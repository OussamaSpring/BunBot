using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using System.Diagnostics;

namespace BunBot.Services.Models;

public sealed record ModelDownloadProgress(
    double Percentage,
    long BytesDownloaded,
    long TotalBytes,
    double BytesPerSecond,
    TimeSpan? EstimatedRemaining);

public class ModelDownloader
{
    private readonly IModelRepository _modelRepository;
    private readonly ISettingsRepository _settingsRepository;

    public ModelDownloader(IModelRepository modelRepository,
        ISettingsRepository settingsRepository)
    {
        _modelRepository = modelRepository;
        _settingsRepository = settingsRepository;
    }

    public Task DownloadModelAsync(
        ModelMetadata model,
        string downloadUrl,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
        => DownloadModelAsync(
            model,
            downloadUrl,
            progress == null ? null : new Progress<ModelDownloadProgress>(p => progress.Report(p.Percentage)),
            ct);

    public async Task DownloadModelAsync(
        ModelMetadata model,
        string downloadUrl,
        IProgress<ModelDownloadProgress>? progress,
        CancellationToken ct = default)
    {
        var modelsDir = await ResolveModelDirectoryAsync();
        var modelFolder = Path.Combine(modelsDir, model.Id);
        Directory.CreateDirectory(modelFolder);

        var filePath = Path.Combine(modelFolder, model.FileName);
        var tempPath = filePath + ".part";

        try
        {
            using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("BunBot/1.0");

            using var response = await http.GetAsync(downloadUrl,
                HttpCompletionOption.ResponseHeadersRead, ct);

            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? model.SizeBytes;
            var buffer = new byte[81920]; // 80KB buffer
            long downloadedBytes = 0;

            var sw = Stopwatch.StartNew();
            long lastReportMs = 0;
            long lastReportBytes = 0;
            double smoothedSpeed = 0;

            await using (var contentStream = await response.Content.ReadAsStreamAsync(ct))
            await using (var fileStream = new FileStream(tempPath, FileMode.Create,
                FileAccess.Write, FileShare.None, buffer.Length, true))
            {
                int bytesRead;
                while ((bytesRead = await contentStream.ReadAsync(buffer, ct)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
                    downloadedBytes += bytesRead;

                    var elapsedMs = sw.ElapsedMilliseconds;
                    if (elapsedMs - lastReportMs >= 200)
                    {
                        var deltaSeconds = (elapsedMs - lastReportMs) / 1000.0;
                        var instantSpeed = deltaSeconds > 0
                            ? (downloadedBytes - lastReportBytes) / deltaSeconds
                            : 0;
                        smoothedSpeed = smoothedSpeed <= 0
                            ? instantSpeed
                            : (smoothedSpeed * 0.7) + (instantSpeed * 0.3);

                        lastReportMs = elapsedMs;
                        lastReportBytes = downloadedBytes;

                        var pct = totalBytes > 0 ? (double)downloadedBytes / totalBytes * 100.0 : 0;
                        TimeSpan? eta = totalBytes > 0 && smoothedSpeed > 0
                            ? TimeSpan.FromSeconds(Math.Max(0, (totalBytes - downloadedBytes) / smoothedSpeed))
                            : null;
                        progress?.Report(new ModelDownloadProgress(pct, downloadedBytes, totalBytes, smoothedSpeed, eta));
                    }
                }
            }

            if (totalBytes > 0)
                progress?.Report(new ModelDownloadProgress(100, downloadedBytes, totalBytes, smoothedSpeed, TimeSpan.Zero));

            File.Move(tempPath, filePath, overwrite: true);
        }
        catch
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
            throw;
        }

        // Update model record
        model.FolderPath = modelFolder;
        model.DownloadUrl = downloadUrl;
        model.SizeBytes = new FileInfo(filePath).Length;
        model.IsDownloaded = true;

        var existing = await _modelRepository.GetByIdAsync(model.Id);
        if (existing == null)
            await _modelRepository.AddAsync(model);
        else
            await _modelRepository.UpdateAsync(model);

        await _modelRepository.SetDownloadedAsync(model.Id, true);
    }

    public async Task DeleteModelAsync(string modelId)
    {
        var model = await _modelRepository.GetByIdAsync(modelId);
        if (model == null) return;

        if (!string.IsNullOrWhiteSpace(model.FolderPath) && Directory.Exists(model.FolderPath))
            Directory.Delete(model.FolderPath, recursive: true);

        await _modelRepository.SetDownloadedAsync(modelId, false);

        var activeId = await _settingsRepository.GetValueAsync("ActiveModelId");
        if (activeId == modelId)
            await _settingsRepository.SetValueAsync("ActiveModelId", string.Empty);
    }

    private async Task<string> ResolveModelDirectoryAsync()
    {
        var saved = await _settingsRepository.GetValueAsync("ModelsDirectory");

        if (!string.IsNullOrWhiteSpace(saved) && Directory.Exists(saved))
            return saved;

        // Default: %APPDATA%/BunBot/Models
        var defaultDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "BunBot", "Models");

        Directory.CreateDirectory(defaultDir);
        await _settingsRepository.SetValueAsync("ModelsDirectory", defaultDir);
        return defaultDir;
    }
}