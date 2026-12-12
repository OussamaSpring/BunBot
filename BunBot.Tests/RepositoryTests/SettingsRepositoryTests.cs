using BunBot.Data.Database;
using BunBot.Data.Repositories;
using BunBot.Data.Repositories.Interfaces;

namespace BunBot.Tests.RepositoryTests;

public class SettingsRepositoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ISettingsRepository _settingsRepository;

    public SettingsRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "BunBotTests_" + Guid.NewGuid().ToString("N"));
        var dbPath = Path.Combine(_tempDir, "test.db");
        var connection = new DatabaseConnection(dbPath);
        new DatabaseInitializer(connection).Initialize();
        _settingsRepository = new SettingsRepository(connection);
    }

    [Fact]
    public async Task SetAndGetValueAsync_PersistsAndUpdatesSetting()
    {
        await _settingsRepository.SetValueAsync("Theme", "Dark");
        var retrieved = await _settingsRepository.GetValueAsync("Theme");
        Assert.Equal("Dark", retrieved);
    }

    [Fact]
    public async Task Initialize_SeedsDefaultSettings()
    {
        var theme = await _settingsRepository.GetValueAsync("Theme");
        var version = await _settingsRepository.GetValueAsync("AppVersion");

        Assert.Equal("System", theme);
        Assert.Equal("1.0.0", version);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}
