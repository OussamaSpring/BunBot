using Microsoft.Data.Sqlite;

namespace BunBot.Data.Database;

public class DatabaseConnection
{
    private readonly string _connectionString;

    public DatabaseConnection() : this(null)
    {
    }

    public DatabaseConnection(string? dbPath)
    {
        if (string.IsNullOrWhiteSpace(dbPath))
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var dbFolder = Path.Combine(appData, "BunBot");
            Directory.CreateDirectory(dbFolder);
            dbPath = Path.Combine(dbFolder, "bunbot.db");
        }
        else
        {
            var dir = Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);
        }

        // Enforce SQLite foreign keys (and ON DELETE CASCADE) on every opened connection
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            ForeignKeys = true
        }.ToString();
    }

    public SqliteConnection CreateConnection()
        => new SqliteConnection(_connectionString);
}