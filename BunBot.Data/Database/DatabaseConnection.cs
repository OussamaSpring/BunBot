using Microsoft.Data.Sqlite;

namespace BunBot.Data.Database;

public class DatabaseConnection
{
    private readonly string _connectionString;

    public DatabaseConnection()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dbFolder = Path.Combine(appData, "BunBot");
        Directory.CreateDirectory(dbFolder);
        var dbPath = Path.Combine(dbFolder, "bunbot.db");
        _connectionString = $"Data Source={dbPath}";
    }

    public SqliteConnection CreateConnection()
        => new SqliteConnection(_connectionString);
}