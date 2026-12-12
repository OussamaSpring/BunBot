using BunBot.App.Services;
using BunBot.App.Services.Interfaces;
using BunBot.Data.Database;
using BunBot.Data.Repositories;
using BunBot.Data.Repositories.Interfaces;
using BunBot.Services;
using BunBot.Services.Chat;
using BunBot.Services.Documents;
using BunBot.Services.Models;
using BunBot.Services.Runtime;
using BunBot.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Threading;

namespace BunBot.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services, Dispatcher);
        Services = services.BuildServiceProvider();

        // Initialize database
        Services.GetRequiredService<DatabaseInitializer>().Initialize();

        // Apply saved theme
        Services.GetRequiredService<IThemeService>().ApplySavedTheme();
    }

    private static void ConfigureServices(IServiceCollection services, Dispatcher dispatcher)
    {
        // Database
        services.AddSingleton<DatabaseConnection>();
        services.AddSingleton<DatabaseInitializer>();

        // Repositories
        services.AddSingleton<IChatRepository, ChatRepository>();
        services.AddSingleton<IMessageRepository, MessageRepository>();
        services.AddSingleton<ISettingsRepository, SettingsRepository>();
        services.AddSingleton<IModelRepository, ModelRepository>();

        // Services
        services.AddSingleton<IModelRuntime, LlamaCppRuntime>();
        services.AddSingleton<ModelRegistry>();
        services.AddSingleton<ModelDownloader>();
        services.AddSingleton<ChatService>();
        services.AddSingleton<DataTransferService>();
        services.AddSingleton<IDocumentExtractor, PlainTextExtractor>();
        services.AddSingleton<IDocumentExtractor, DocxTextExtractor>();
        services.AddSingleton<IDocumentExtractor, PdfTextExtractor>();
        services.AddSingleton<DocumentContextService>();

        // App services
        services.AddSingleton(dispatcher);
        services.AddSingleton<IThemeService, ThemeService>();

        // ViewModels
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<SettingsViewModel>();
        //services.AddSingleton<ChatViewModel>();
        //services.AddSingleton<ModelSelectorViewModel>();
        //services.AddSingleton<SidebarViewModel>();
    }
}