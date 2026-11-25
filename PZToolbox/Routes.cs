using Microsoft.Extensions.DependencyInjection;
using PZToolBox.Pages;
using Wpf.Ui.Controls;

namespace PZToolBox;

public class PageRoute
{
    public string Name { get; }
    public Type PageType { get; }
    public Type ViewModelType { get; }

    public IconElement? Icon { get; }
    public PageRoute(string name, Type pageType, Type viewModelType, IconElement? icon = default)
    {
        Name = name;
        PageType = pageType;
        ViewModelType = viewModelType;
        Icon = icon;
    }
}

internal static class Routes
{
    public static Type HomePage = typeof(HomePage);
    public static List<PageRoute> Pages = new();

    public static void AddPageRoutes(IServiceCollection service)
    {
        AddPageRoute<HomePage, HomePageViewModel>(service, nameof(Translations.HomePage), SymbolRegular.Home24);
        AddPageRoute<HashComputePage, HashComputePageViewModel>(service, nameof(Translations.ComputeHashPage), SymbolRegular.DataHistogram24);
        AddPageRoute<LocaleEncodingPage, LocaleEncodingPageViewModel>(service, nameof(Translations.LocaleEncodingPage), SymbolRegular.TextboxSettings24);
        AddPageRoute<QRCodePage, QRCodePageViewModel>(service, nameof(Translations.QRCodePage), SymbolRegular.QrCode24);

        AddPageRoute<SettingsPage, SettingsPageViewModel>(service, nameof(Translations.SettingsPage), SymbolRegular.Settings24);
    }

    private static void AddPageRoute<T, TVM>(IServiceCollection service, string name, SymbolRegular icon = default)
    {
        service.AddSingleton(typeof(T));
        service.AddSingleton(typeof(TVM));
        Pages.Add(new PageRoute(name, typeof(T), typeof(TVM), new SymbolIcon(icon)));
    }
}
