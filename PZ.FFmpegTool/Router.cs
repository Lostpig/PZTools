using Avalonia.Controls.Templates;
using Microsoft.Extensions.DependencyInjection;
using PZ.FFmpegTool.Modules.Shared;
using PZ.RxAvalonia.Shared;

namespace PZ.FFmpegTool;

internal class Routes
{
    static public readonly NavItem[] Pages = [
        new("TaskQueue", () => LL.Pages.TaskQueue, MIcon.ListBoxOutline, typeof(Modules.TaskQueue.TaskQueuePage)),
        NavItem.Separator,
        new("PresetManager", () => LL.Pages.PresetManager, MIcon.Files, typeof(Modules.PresetManager.PresetManagerPage)),
        new("FilesScanner", () => LL.Pages.FilesScanner, MIcon.FileFind, typeof(Modules.FilesScanner.FilesScannerPage)),
        NavItem.Separator,
        new("PresetRule", () => LL.Pages.PresetRule, MIcon.CardBulletedSettings, typeof(Modules.Shared.NotFoundPage)),
        new("OutputRule", () => LL.Pages.OutputRule, MIcon.BoxSettings, typeof(Modules.Shared.NotFoundPage)),
        NavItem.Separator,
        new("Setting", () => LL.Pages.Settings, MIcon.Settings, typeof(Modules.Settings.SettingsPage)),
#if DEBUG
        new("Dev", () => "Dev", MIcon.DeveloperBoard, typeof(Modules.Dev.DevPage)),
#endif
    ];
}

internal class PageLocator : IDataTemplate
{
    private readonly Dictionary<Type, PZPage> _views = [];
    private PZPage? _current;
    private readonly IServiceProvider _serviceProvider;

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

