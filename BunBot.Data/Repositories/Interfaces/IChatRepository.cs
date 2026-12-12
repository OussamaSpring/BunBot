using BunBot.Models;

namespace BunBot.Data.Repositories.Interfaces;

public interface IChatRepository
{
    Task<IEnumerable<Chat>> GetAllAsync();
    Task<Chat?> GetByIdAsync(string id);
    Task<IEnumerable<Chat>> SearchAsync(string query);
    Task AddAsync(Chat chat);
    Task UpdateTitleAsync(string id, string title);
    Task UpdateTimestampAsync(string id);
    Task DeleteAsync(string id);
    Task DeleteAllAsync();
    Task<int> ImportBundleAsync(
        IEnumerable<ModelMetadata> models,
        IEnumerable<Chat> chats,
        IEnumerable<Message> messages);
}