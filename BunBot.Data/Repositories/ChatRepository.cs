using BunBot.Data.Database;
using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using Dapper;

namespace BunBot.Data.Repositories;

public class ChatRepository : IChatRepository
{
    private readonly DatabaseConnection _connection;

    public ChatRepository(DatabaseConnection connection)
    {
        _connection = connection;
    }

    public async Task<IEnumerable<Chat>> GetAllAsync()
    {
        using var db = _connection.CreateConnection();
        return await db.QueryAsync<Chat>(
            "SELECT * FROM Chats ORDER BY UpdatedAt DESC");
    }

    public async Task<Chat?> GetByIdAsync(string id)
    {
        using var db = _connection.CreateConnection();
        return await db.QueryFirstOrDefaultAsync<Chat>(
            "SELECT * FROM Chats WHERE Id = @Id", new { Id = id });
    }

    // TODO: Make this method more efficient by using a full-text search index or a more advanced search algorithm.
    public async Task<IEnumerable<Chat>> SearchAsync(string query)
    {
        using var db = _connection.CreateConnection();
        return await db.QueryAsync<Chat>(@"
            SELECT DISTINCT c.* FROM Chats c
            LEFT JOIN Messages m ON m.ChatId = c.Id
            WHERE c.Title LIKE @Query OR m.Content LIKE @Query
            ORDER BY c.UpdatedAt DESC",
            new { Query = $"%{query}%" });
    }

    // TODO: Adjust the function add later to create ids by itself
    public async Task AddAsync(Chat chat)
    {

        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(@"
            INSERT INTO Chats (Id, Title, ModelId, CreatedAt, UpdatedAt)
            VALUES (@Id, @Title, @ModelId, @CreatedAt, @UpdatedAt)", chat);
    }

    public async Task UpdateTitleAsync(string id, string title)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(@"
            UPDATE Chats SET Title = @Title, UpdatedAt = datetime('now')
            WHERE Id = @Id", new { Id = id, Title = title });
    }

    public async Task UpdateTimestampAsync(string id)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(
            "UPDATE Chats SET UpdatedAt = datetime('now') WHERE Id = @Id",
            new { Id = id });
    }

    public async Task DeleteAsync(string id)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(
            "DELETE FROM Chats WHERE Id = @Id", new { Id = id });
    }

    public async Task DeleteAllAsync()
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync("DELETE FROM Chats");
    }
}