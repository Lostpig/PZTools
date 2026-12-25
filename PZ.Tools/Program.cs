using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using Material.Icons.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using PZ.RxAvalonia.Shared.Service;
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

    private static void InitializeApplication()
    {
        ServiceCollection services = new();

        // services
        VariantsService variants = new();
        BroadcastService broadcast = new();
        MainWindow mainWindow = new(variants, broadcast);

        ExceptionService exceptionService = new(broadcast, _logger);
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

        services.AddSingleton(_logger);
        services.AddSingleton(variants);
        services.AddSingleton(broadcast);
        services.AddSingleton(exceptionService);
        services.AddSingleton(translate);
        services.AddSingleton(notification);
        services.AddSingleton(dialogService);
        services.AddSingleton(router);

        // page models
        services.AddSingleton<Modules.Settings.SettingsPageModel>();
        services.AddSingleton<Modules.HashCompute.HashComputePageModel>();
        services.AddSingleton<Modules.ImageResize.ImageResizePageModel>();
        services.AddSingleton<Modules.FilesScanner.FilesScannerPageModel>();

        var sp = services.BuildServiceProvider();
        PageLocator pageLocator = new(sp);

        ApplicationContext.Current.SetInstance(mainWindow);
        ApplicationContext.Current.SetInstance(sp);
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

        InitializeApplication();
        var mainWin = ApplicationContext.Current.GetInstance<MainWindow>();
        lifetime.MainWindow = mainWin;
        mainWin.SetView(new MainView());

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

