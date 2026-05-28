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
    }
}