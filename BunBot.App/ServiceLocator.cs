using Microsoft.Extensions.DependencyInjection;

namespace BunBot.App;

public static class ServiceLocator
{
    public static T Get<T>() where T : notnull
        => App.Services.GetRequiredService<T>();
}