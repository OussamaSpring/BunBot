using Dapper;
using Microsoft.Data.Sqlite;

namespace BunBot.Data.Database;

public class DatabaseInitializer
{
    private readonly DatabaseConnection _connection;

    public DatabaseInitializer(DatabaseConnection connection)
    {
        _connection = connection;
    }

    public void Initialize()
    {
        using var db = _connection.CreateConnection();
        db.Open();
        db.Execute(Schema.CreateTables);
        EnsureModelColumns(db);
    }

    private static void EnsureModelColumns(SqliteConnection db)
    {
        var existingColumns = db.Query<string>(
            "SELECT name FROM pragma_table_info('Models');")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var additions = new (string Name, string Definition)[]
        {
            ("ParameterSize", "TEXT NOT NULL DEFAULT ''"),
            ("Description", "TEXT NOT NULL DEFAULT ''"),
            ("Rating", "TEXT NOT NULL DEFAULT ''"),
            ("DownloadUrl", "TEXT NOT NULL DEFAULT ''")
        };

        foreach (var (name, definition) in additions)
        {
            if (!existingColumns.Contains(name))
                db.Execute($"ALTER TABLE Models ADD COLUMN {name} {definition};");
        }
    }
}