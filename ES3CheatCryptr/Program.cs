using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Notifications;
using ES3CheatCryptr.Common;
using Semi.Avalonia;

namespace ES3CheatCryptr;

internal sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp(args);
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
            })
#if DEBUG
            .UseHotReload()
#endif
            .SetupWithLifetime(lifetime);

        // if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
        // {
        //     //app.UseManagedSystemDialogs();
        // }

        MainWindow mainWindow = new();
        var notificationManager = new WindowNotificationManager(mainWindow)
        {
            MaxItems = 3,
            Position = NotificationPosition.BottomRight
        };
        var notification = new PzNotification(notificationManager);
        mainWindow.BuildContent(notification);

        lifetime.MainWindow = mainWindow;
        lifetime.Start(args);
    }

}
