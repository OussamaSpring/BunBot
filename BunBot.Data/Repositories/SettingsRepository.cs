using BunBot.Data.Database;
using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using Dapper;

namespace BunBot.Data.Repositories;

public class SettingsRepository : ISettingsRepository
{
    private readonly DatabaseConnection _connection;

    public SettingsRepository(DatabaseConnection connection)
    {
        _connection = connection;
    }

    public async Task<string?> GetValueAsync(string key)
    {
        using var db = _connection.CreateConnection();
        return await db.QueryFirstOrDefaultAsync<string>(
            "SELECT Value FROM Settings WHERE Key = @Key", new { Key = key });
    }

    public async Task SetValueAsync(string key, string value)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(@"
            INSERT INTO Settings (Key, Value, UpdatedAt)
            VALUES (@Key, @Value, datetime('now'))
            ON CONFLICT(Key) DO UPDATE SET Value = @Value, UpdatedAt = datetime('now')",
            new { Key = key, Value = value });
    }

    public async Task<IEnumerable<UserSettings>> GetAllAsync()
    {
        using var db = _connection.CreateConnection();
        return await db.QueryAsync<UserSettings>("SELECT * FROM Settings");
    }
}