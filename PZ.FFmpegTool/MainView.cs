using Avalonia.Styling;
using Material.Icons.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using PZ.FFmpegTool.Modules.Shared;
using PZ.FFmpegTool.Services;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using System.Reactive.Linq;
using System.Reflection;
using Ursa.Controls;

namespace PZ.FFmpegTool;

internal class MainView : PZComponent
{
    private readonly PageRouter _router;
    private readonly TranslateService _translate;
    private readonly ExceptionService _exception;
    private readonly NotificationService _notification;

    public MainView() : base(ViewInitializationStrategy.Lazy)
    {
        _router = Provider.GetRequiredService<PageRouter>();
        _translate = Provider.GetRequiredService<TranslateService>();
        _exception = Provider.GetRequiredService<ExceptionService>();
        _notification = Provider.GetRequiredService<NotificationService>();

        var broadcast = Provider.GetRequiredService<BroadcastService>();
        broadcast.ExceptionCatched.Subscribe(ErrorProxy_OnCatched);
        broadcast.Broadcast.Subscribe(OnBroadCast);

        var variants = Provider.GetRequiredService<VariantsService>();
        var theme = variants.GetVariant(VariantFields.Theme);

        App.RequestedThemeVariant = theme switch
        {
            "dark" => ThemeVariant.Dark,
            "light" => ThemeVariant.Light,
            _ => ThemeVariant.Default,
        };

        var language = variants.GetVariant(VariantFields.Language);
        if (string.IsNullOrWhiteSpace(language)) language = _translate.Default;

        try
        {
            _translate.ChangeLanguage(language);
        }
        catch (Exception ex)
        {
            _exception.CatchException(ex);
        }

        Initialize();
    }

    private void OnBroadCast(string e)
    {
        if (e == BroadcastEvent.LanguageChanged) UpdateState();
    }
    private void ErrorProxy_OnCatched(string msg)
    {
        _notification.Error(msg);
    }

    private NavMenuItem NavItemTemplate(NavItem p)
    {
        if (p.IsSeparator)
        {
            return new NavMenuItem() { IsSeparator = true };
        }

        var micon = MaterialIcon(p.Icon, 24).BindClass(_router.CurrentPage.Select(c => c == p), "Active");
        var header = HStackPanel().Spacing(8)
                .Children(
                PzText(() => p.PageName).FontSize(16).Align(Aligns.VCenter),
                new Label()
                    .IsVisible(p.Status.Select(s => !string.IsNullOrEmpty(s)))
                    .Content(p.Status)
                    .Classes("Ghost")
                    .Classes("Orange")
                    .Theme(StaticResource<ControlTheme>("TagLabel"))
            );

        return new NavMenuItem()
        {
            Header = header,
            Icon = micon,
            DataContext = p
        };
    }
    protected override Control Build()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3);
#if DEBUG
        version += " (Debug)";
#endif
        var pageLocator = ApplicationContext.Current.GetInstance<PageLocator>();

        var menu = new NavMenu
        {
            ExpandWidth = 280,
            IsHorizontalCollapsed = false,
            Header = VStackPanel(Aligns.HCenter)
                .Margin(8, 32, 8, 24)
                .Children(
                    PzText("PZ.FFmpegTool", "H3")
                        .Theme(StaticResource<ControlTheme>("TitleTextBlock"))
                        .Align(Aligns.HCenter),
                    PzText(version, "Tertiary")
                        .Align(Aligns.HCenter)
                )
        };
        menu.Styles(
            new Style<MaterialIcon>().Foreground(StaticColor("SemiGrey5")),
            new Style<MaterialIcon>(s => s.Class("Active")).Foreground(StaticColor("SemiBlue5"))
        );
        foreach (var p in Routes.Pages)
        {
            menu.Items.Add(NavItemTemplate(p));
        }

        BindingRouter(menu);

        return new Panel()
            .Children(
                PzGrid(cols: "auto, *")
                .Children(
                     new Border().Col(0)
                        .Padding(8, 4)
                        .Align(Aligns.VStretch)
                        .Theme(DynamicResource("CardBorder", TypeConverter<ControlTheme>))
                        .Child(menu),
                     new ContentControl().Col(1).Margin(12, 36, 12, 12)
                        .ContentTemplate(pageLocator)
                        .Content(_router.CurrentPage)
                )
            );
    }

    private void BindingRouter(NavMenu menu)
    {
        menu.SelectionChanged += Menu_SelectionChanged;
        _router.CurrentPage.Subscribe(p =>
        {
            if (menu.SelectedItem is NavItem si)
            {
                if (si != p) menu.SelectedItem = p;
            }
        });
    }
    private void Menu_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.Source is NavMenu menu && menu.SelectedItem is NavItem p)
        {
            _router.CurrentPage.OnNext(p);
        }
    }
}
