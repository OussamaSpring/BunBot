using BunBot.Models;

namespace BunBot.Data.Repositories.Interfaces;

public interface IMessageRepository
{
    Task<IEnumerable<Message>> GetByChatIdAsync(string chatId);
    Task AddAsync(Message message);
    Task UpdateContentAsync(string id, string content);
    Task DeleteAsync(string id);
    Task DeleteByChatIdAsync(string chatId);
}