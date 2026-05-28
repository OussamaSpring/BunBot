using BunBot.Models;

namespace BunBot.Data.Repositories.Interfaces;

public interface IModelRepository
{
    Task<IEnumerable<ModelMetadata>> GetAllAsync();
    Task<ModelMetadata?> GetByIdAsync(string id);
    Task AddAsync(ModelMetadata model);
    Task UpdateAsync(ModelMetadata model);
    Task DeleteAsync(string id);
    Task SetDownloadedAsync(string id, bool isDownloaded);
}