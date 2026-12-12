using BunBot.Data.Database;
using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using Dapper;

namespace BunBot.Data.Repositories;

public class MessageRepository : IMessageRepository
{
    private readonly DatabaseConnection _connection;

    public MessageRepository(DatabaseConnection connection)
    {
        _connection = connection;
    }

    public async Task<IEnumerable<Message>> GetByChatIdAsync(string chatId)
    {
        using var db = _connection.CreateConnection();
        return await db.QueryAsync<Message>(
            "SELECT * FROM Messages WHERE ChatId = @ChatId ORDER BY CreatedAt ASC",
            new { ChatId = chatId });
    }

    public async Task AddAsync(Message message)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(@"
            INSERT INTO Messages (Id, ChatId, Role, Content, CreatedAt)
            VALUES (@Id, @ChatId, @Role, @Content, @CreatedAt)", message);
    }

    public async Task UpdateContentAsync(string id, string content)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(
            "UPDATE Messages SET Content = @Content WHERE Id = @Id",
            new { Id = id, Content = content });
    }

    public async Task DeleteAsync(string id)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(
            "DELETE FROM Messages WHERE Id = @Id",
            new { Id = id });
    }

    public async Task DeleteByChatIdAsync(string chatId)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(
            "DELETE FROM Messages WHERE ChatId = @ChatId",
            new { ChatId = chatId });
    }
}