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

    public async Task<int> ImportBundleAsync(
        IEnumerable<ModelMetadata> models,
        IEnumerable<Chat> chats,
        IEnumerable<Message> messages)
    {
        using var db = _connection.CreateConnection();
        await db.OpenAsync();
        using var tx = db.BeginTransaction();

        foreach (var model in models)
        {
            await db.ExecuteAsync(@"
                INSERT OR IGNORE INTO Models
                    (Id, Name, FileName, FolderPath, ContextSize, Temperature,
                     MaxTokens, Threads, GpuLayers, SizeBytes, ParameterSize,
                     Description, Rating, DownloadUrl, Tags, IsDownloaded, CreatedAt)
                VALUES
                    (@Id, @Name, @FileName, '', @ContextSize, @Temperature,
                     @MaxTokens, @Threads, @GpuLayers, @SizeBytes, @ParameterSize,
                     @Description, @Rating, @DownloadUrl, @Tags, 0, @CreatedAt)",
                model, tx);
        }

        var messagesByChat = messages.ToLookup(m => m.ChatId);
        int importedChats = 0;

        foreach (var chat in chats)
        {
            var rows = await db.ExecuteAsync(@"
                INSERT OR IGNORE INTO Chats (Id, Title, ModelId, CreatedAt, UpdatedAt)
                VALUES (@Id, @Title, @ModelId, @CreatedAt, @UpdatedAt)",
                chat, tx);

            if (rows > 0)
            {
                importedChats++;
                foreach (var msg in messagesByChat[chat.Id])
                {
                    await db.ExecuteAsync(@"
                        INSERT OR IGNORE INTO Messages (Id, ChatId, Role, Content, CreatedAt)
                        VALUES (@Id, @ChatId, @Role, @Content, @CreatedAt)",
                        msg, tx);
                }
            }
        }

        tx.Commit();
        return importedChats;
    }
}