using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Material.Icons.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using PZ.Tools.Common;
using PZ.Tools.Services;
using Semi.Avalonia;

namespace PZ.Tools;


internal sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp(args);

    private static ServiceProvider CreatePZServices()
    {
        ServiceCollection services = new();

        // services
        VariantsService variants = new();
        BroadcastService broadcast = new();
        ExceptionService exceptionService = new(broadcast, _logger);
        TranslateService translate = new(exceptionService, broadcast);
        NotificationService notification = new();
        PageRouter router = new();
        services.AddSingleton(_logger);
        services.AddSingleton(variants);
        services.AddSingleton(broadcast);
        services.AddSingleton(exceptionService);
        services.AddSingleton(translate);
        services.AddSingleton(notification);
        services.AddSingleton(router);

        // page models
        services.AddSingleton<Modules.Settings.SettingsPageModel>();
        services.AddSingleton<Modules.HashCompute.HashComputePageModel>();
        services.AddSingleton<Modules.ImageResize.ImageResizePageModel>();
        services.AddSingleton<Modules.FilesScanner.FilesScannerPageModel>();

        return services.BuildServiceProvider();
    }

    public static void BuildAvaloniaApp(string[] args)
    {
        var lifetime = new ClassicDesktopStyleApplicationLifetime { Args = args, ShutdownMode = ShutdownMode.OnLastWindowClose };
        var app = AppBuilder.Configure<Application>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace()
            .AfterSetup(b =>
            {
                b.Instance?.Styles.Add(new SemiTheme());
                b.Instance?.Styles.Add(new Ursa.Themes.Semi.UrsaSemiTheme());
                b.Instance?.Styles.Add(new MaterialIconStyles(null));

                ApplicationContext.Current.SetInstance(b.Instance!);
            })
#if DEBUG
            .UseHotReload()
#endif
            .SetupWithLifetime(lifetime);

        // if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
        // {
        //     //app.UseManagedSystemDialogs();
        // }

        var serviceProvider = CreatePZServices();
        PageLocator pageLocator = new(serviceProvider);
        MainWindow mainWindow = new(serviceProvider);

        
        ApplicationContext.Current.SetInstance(mainWindow);
        ApplicationContext.Current.SetInstance(serviceProvider);
        ApplicationContext.Current.SetInstance(pageLocator);

        lifetime.MainWindow = mainWindow;
        mainWindow.SetView(new MainView());

        Dispatcher.UIThread.UnhandledException += OnUnhandledException;
        lifetime.Start(args);
    }

    private static readonly LogService _logger = new();
    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Log the exception
        _logger.Error(e.Exception);

        // Optionally prevent the application from crashing
        e.Handled = true;
    }
}

