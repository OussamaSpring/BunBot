using BunBot.Data.Database;
using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using Dapper;

namespace BunBot.Data.Repositories;

public class ModelRepository : IModelRepository
{
    private readonly DatabaseConnection _connection;

    public ModelRepository(DatabaseConnection connection)
    {
        _connection = connection;
    }

    public async Task<IEnumerable<ModelMetadata>> GetAllAsync()
    {
        using var db = _connection.CreateConnection();
        return await db.QueryAsync<ModelMetadata>("SELECT * FROM Models");
    }

    public async Task<ModelMetadata?> GetByIdAsync(string id)
    {
        using var db = _connection.CreateConnection();
        return await db.QueryFirstOrDefaultAsync<ModelMetadata>(
            "SELECT * FROM Models WHERE Id = @Id", new { Id = id });
    }

    public async Task AddAsync(ModelMetadata model)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(@"
            INSERT INTO Models
                (Id, Name, FileName, FolderPath, ContextSize, Temperature,
                 MaxTokens, Threads, GpuLayers, SizeBytes, ParameterSize,
                 Description, Rating, DownloadUrl, Tags, IsDownloaded, CreatedAt)
            VALUES
                (@Id, @Name, @FileName, @FolderPath, @ContextSize, @Temperature,
                 @MaxTokens, @Threads, @GpuLayers, @SizeBytes, @ParameterSize,
                 @Description, @Rating, @DownloadUrl, @Tags, @IsDownloaded, @CreatedAt)",
            model);
    }

    public async Task UpdateAsync(ModelMetadata model)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(@"
            UPDATE Models SET
                Name          = @Name,
                FileName      = @FileName,
                FolderPath    = @FolderPath,
                ContextSize   = @ContextSize,
                Temperature   = @Temperature,
                MaxTokens     = @MaxTokens,
                Threads       = @Threads,
                GpuLayers     = @GpuLayers,
                SizeBytes     = @SizeBytes,
                ParameterSize = @ParameterSize,
                Description   = @Description,
                Rating        = @Rating,
                DownloadUrl   = @DownloadUrl,
                Tags          = @Tags
            WHERE Id = @Id", model);
    }

    public async Task DeleteAsync(string id)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(
            "DELETE FROM Models WHERE Id = @Id", new { Id = id });
    }

    public async Task SetDownloadedAsync(string id, bool isDownloaded)
    {
        using var db = _connection.CreateConnection();
        await db.ExecuteAsync(@"
            UPDATE Models SET IsDownloaded = @IsDownloaded WHERE Id = @Id",
            new { Id = id, IsDownloaded = isDownloaded ? 1 : 0 });
    }
}