using BunBot.Models;

namespace BunBot.Data.Repositories.Interfaces;

public interface IMessageRepository
{
    Task<IEnumerable<Message>> GetByChatIdAsync(string chatId);
    Task AddAsync(Message message);
    Task DeleteByChatIdAsync(string chatId);
}