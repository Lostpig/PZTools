using System.Windows;
using System.Windows.Threading;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Wpf.Ui;
using Wpf.Ui.DependencyInjection;
using PZToolBox.Services;
using PZToolBox.Common;

namespace PZToolBox;

public partial class App : Application
{
    private static readonly IHost _host = ConfigureHost();
    public static string BasePath { get; private set; } = GetBasePath();
    private static IHost ConfigureHost()
    {
        var host = Host.CreateDefaultBuilder();
        // Configuration
        host.ConfigureAppConfiguration(c =>
        {
            var basePath =
                Path.GetDirectoryName(AppContext.BaseDirectory)
                ?? throw new DirectoryNotFoundException(
                    "Unable to find the base directory of the application."
                );
            _ = c.SetBasePath(basePath);
        });

        // Services
        _ = host.ConfigureServices(static (context, services) =>
        {
            // wpf ui services
            services.AddNavigationViewPageProvider();
            services.AddHostedService<ApplicationHostService>();
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<ITaskBarService, TaskBarService>();
            services.AddSingleton<ISnackbarService, SnackbarService>();
            services.AddSingleton<IContentDialogService, ContentDialogService>();
            services.AddSingleton<INavigationService, NavigationService>();

            // custom service
            SettingsService settingsService = new();
            services.AddSingleton<SettingsService>(settingsService);
            TranslationsManager.Initialize(settingsService.Language);

            // Main window with navigation
            services.AddSingleton<INavigationWindow, MainWindow>();
            services.AddSingleton<MainWindowViewModel>();

            // pages
            Routes.AddPageRoutes(services);

            // Configuration
            services.Configure<AppConfig>(context.Configuration.GetSection(nameof(AppConfig)));
        });

        return host.Build();
    }
    private static string GetBasePath ()
    {
        return Path.GetDirectoryName(AppContext.BaseDirectory)
               ?? throw new DirectoryNotFoundException(
                   "Unable to find the base directory of the application."
               );
    }
    public static IServiceProvider Services => _host.Services;

    public App()
    {
        InitializeComponent();
    }

    private async void OnStartup(object sender, StartupEventArgs e)
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        await _host.StartAsync();        
    }
    private async void OnExit(object sender, ExitEventArgs e)
    {
        await _host.StopAsync();

        _host.Dispose();
    }
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // For more info see https://docs.microsoft.com/en-us/dotnet/api/system.windows.application.dispatcherunhandledexception?view=windowsdesktop-6.0
    }
}
