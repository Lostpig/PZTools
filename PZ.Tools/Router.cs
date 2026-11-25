using Avalonia.Controls.Templates;
using Microsoft.Extensions.DependencyInjection;
using PZ.Tools.Modules.Shared;
using System.Reactive.Subjects;

namespace PZ.Tools;

internal class Routes
{
    static public readonly NavItem[] Pages = [
        new("HashCompute", () => LD.HashCompute, MIcon.HashtagBox, typeof(Modules.HashCompute.HashComputePage)),
        new("ImageResize", () => LD.ImageResize, MIcon.ImageAlbum, typeof(Modules.ImageResize.ImageResizePage)),
        new("FilesScanner", () => LD.FilesScanner, MIcon.Files, typeof(Modules.FilesScanner.FilesScannerPage)),
        NavItem.Separator,
        new("Setting", () => LD.Setting, MIcon.Settings, typeof(Modules.Settings.SettingsPage)),
#if DEBUG
        new("Dev", () => "Dev", MIcon.DeveloperBoard, typeof(Modules.Dev.DevPage)),
#endif
    ];
}

internal class NavItem(string key, Func<string> pageNameGetter, MIcon icon, Type pageType)
{
    public bool IsSeparator { get; init; } = key == "Separator";
    public string Key { get; init; } = key;
    private readonly Func<string> _getter = pageNameGetter;
    public MIcon Icon { get; init; } = icon;
    public Type PageType { get; init; } = pageType;
    public string PageName => _getter();
    public BehaviorSubject<string> Status { get; init; } = new("");

    public static NavItem Separator = new("Separator", () => "", MIcon.Block, typeof(NotFoundPage));
}

internal class PageRouter
{
    public readonly BehaviorSubject<NavItem> CurrentPage;

    public PageRouter()
    {
        CurrentPage = new(Routes.Pages[0]);
    }

    public static NavItem? GetNavItem(string pageName)
    {
        return Routes.Pages.FirstOrDefault(p => p.Key == pageName);
    }
    public void RouteTo(NavItem record)
    {
        CurrentPage.OnNext(record);
    }
    public void RouteTo(string pageName)
    {
        var p = GetNavItem(pageName);
        if (p != null)
        {
            RouteTo(p);
        }
    }
}

internal class PageLocator : IDataTemplate
{
    private readonly Dictionary<Type, PZPage> _views = [];
    private PZPage? _current;
    private IServiceProvider _serviceProvider;

    public PageLocator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public void Reset()
    {
        _views.Clear();
    }
    public PZPage? GetPage(NavItem pr)
    {
        if (_views.TryGetValue(pr.PageType, out var page))
        {
            return page;
        }

        if (pr.PageType.IsAssignableTo(typeof(PZPage)))
        {
            page = ActivatorUtilities.CreateInstance(_serviceProvider, pr.PageType) as PZPage;

            if (page is not null)
            {
                _views.Add(pr.PageType, page);
                return page;
            }
        }

        return null;
    }
    public Control Build(object? param)
    {
        _current?.OnRouteExit();
        if (param is NavItem pr)
        {
            var page = GetPage(pr);
            if (page is not null)
            {
                page.OnRouteEnter();
                _current = page;
                return page;
            }
        }

        _current = null;
        return new TextBlock() { Text = "create page param error." };
    }

    public bool Match(object? data) => data is NavItem;

}

