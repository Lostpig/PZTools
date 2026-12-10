using Avalonia;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Service;

namespace PZ.FFmpegTool.Modules.Shared;

internal abstract class PZComponent(ViewInitializationStrategy strategy = ViewInitializationStrategy.Lazy) 
    : ComponentBase(strategy)
{
    protected static Application App => ApplicationContext.Current.GetInstance<Application>();
    protected static IServiceProvider Provider => ApplicationContext.Current.GetInstance<IServiceProvider>();

    protected static T? TypeConverter<T>(object? obj) => obj is T t ? t : default;
    protected ControlTheme? StaticTheme(string themeName) => StaticResource<ControlTheme>(themeName);
}

internal abstract class PZPage : PZComponent
{
    public PZPage(ViewInitializationStrategy strategy = ViewInitializationStrategy.Lazy): base(strategy) 
    {
        var broadcaster = Provider.GetRequiredService<BroadcastService>();
        broadcaster.Broadcast.Subscribe(e =>
        {
            if (e == BroadcastEvent.LanguageChanged || e == BroadcastEvent.ThemeChanged)
            {
                UpdateState();
            }
        });
    }

    public virtual void OnRouteEnter() { }
    public virtual void OnRouteExit() { }
}

internal abstract class PZPageModel
{
    protected static Application App => ApplicationContext.Current.GetInstance<Application>();
    protected static IServiceProvider Provider => ApplicationContext.Current.GetInstance<IServiceProvider>();
    protected static IStorageProvider WindowStorage = ApplicationContext.Current.GetInstance<MainWindow>().StorageProvider;

}