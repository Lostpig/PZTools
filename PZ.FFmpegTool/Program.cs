using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using Material.Icons.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using PZ.FFmpegTool.Services;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Service;
using Semi.Avalonia;

namespace PZ.FFmpegTool;


internal sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp(args);

    private static void InitializeApplication(out DBService db, out MainWindow mainWindow, out LogService logger)
    {
        ServiceCollection services = new();

        // services
        db = new();
        logger = new();
        VariantsService variants = new(db);
        BroadcastService broadcast = new();
        mainWindow = new(variants, broadcast);

        ExceptionService exceptionService = new(broadcast, logger);
        LL.Updater langUpdater = new();
        TranslateService translate = new(langUpdater, exceptionService, broadcast);

        WindowNotificationManager wm = new(mainWindow)
        {
            MaxItems = 3,
            Position = NotificationPosition.BottomRight
        };
        NotificationService notification = new(wm);
        DialogService dialogService = new(mainWindow);
        PageRouter router = new(Routes.Pages);

        services.AddSingleton(db);
        services.AddSingleton(logger);
        services.AddSingleton(variants);
        services.AddSingleton(broadcast);
        services.AddSingleton(exceptionService);
        services.AddSingleton(translate);
        services.AddSingleton(notification);
        services.AddSingleton(dialogService);
        services.AddSingleton(router);

        // page models
        services.AddSingleton<Modules.Settings.SettingsPageModel>();
        services.AddSingleton<Modules.PresetManager.PresetManagerPageModel>();
        services.AddSingleton<Modules.FilesScanner.FilesScannerPageModel>();
        services.AddSingleton<Modules.TaskQueue.TaskQueuePageModel>();
        services.AddSingleton<Modules.PresetManager.PresetManagerPageModel>();

        var sp = services.BuildServiceProvider();
        PageLocator pageLocator = new(sp);

        ApplicationContext.Current.SetInstance(mainWindow);
        ApplicationContext.Current.SetInstance<IServiceProvider>(sp);
        ApplicationContext.Current.SetInstance(pageLocator);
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

        InitializeApplication(out DBService db, out MainWindow mainWindow, out LogService logger);
        lifetime.MainWindow = mainWindow;
        mainWindow.SetView(new MainView());

        lifetime.Exit += (sender, e) =>
        {
            db.Dispose();
        };
        Dispatcher.UIThread.UnhandledException += (s, e)=>
        {
            logger.Error(e.Exception);
            // Optionally prevent the application from crashing
            e.Handled = true;
        };

        lifetime.Start(args);
    }
}

