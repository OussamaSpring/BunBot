namespace BunBot.Models;

public class ModelMetadata
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public int ContextSize { get; set; } = 4096;
    public double Temperature { get; set; } = 0.7;
    public int MaxTokens { get; set; } = 2048;
    public int Threads { get; set; } = 4;
    public int GpuLayers { get; set; } = 0;
    public long SizeBytes { get; set; } = 0;
    public string ParameterSize { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Rating { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string Tags { get; set; } = "[]"; // stored as JSON string
    public bool IsDownloaded { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Computed, not stored
    public string FullModelPath => Path.Combine(FolderPath, FileName);
    public double SizeGb => Math.Round(SizeBytes / (1024.0 * 1024.0 * 1024.0), 2);
    public string FormattedSize => SizeBytes >= 1024L * 1024 * 1024
        ? $"{SizeGb:0.##} GB"
        : $"{Math.Round(SizeBytes / (1024.0 * 1024.0), 0):0} MB";
}