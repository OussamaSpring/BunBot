using BunBot.Models;

namespace BunBot.Data.Repositories.Interfaces;

public interface ISettingsRepository
{
    Task<string?> GetValueAsync(string key);
    Task SetValueAsync(string key, string value);
    Task<IEnumerable<UserSettings>> GetAllAsync();
}