using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using Wpf.Ui.Abstractions;
using Wpf.Ui.Controls;
using Wpf.Ui;
using PZToolBox.Pages;
using PZToolBox.Services;
using System.Windows.Data;

namespace PZToolBox;

public partial class MainWindow : INavigationWindow
{
    public MainWindowViewModel ViewModel { get; }
    public INavigationView GetNavigation() => RootNavigation;
    public bool Navigate(Type pageType) => RootNavigation.Navigate(pageType);

    public MainWindow(INavigationService navigationService,
                      IContentDialogService contentDialogService,
                      ISnackbarService snackbarService,
                      SettingsService settingsService, 
                      MainWindowViewModel vm)
    {
        InitializeComponent();
        ViewModel = vm;
        DataContext = this;

        Wpf.Ui.Appearance.SystemThemeWatcher.Watch(this);

        navigationService.SetNavigationControl(RootNavigation);
        snackbarService.SetSnackbarPresenter(SnackbarPresenter);
        contentDialogService.SetDialogHost(RootContentDialog);
    }

    public void SetPageService(INavigationViewPageProvider navigationViewPageProvider)
    {
        RootNavigation.SetPageProviderService(navigationViewPageProvider);
    }
    public void SetServiceProvider(IServiceProvider serviceProvider)
    {
        throw new NotImplementedException();
    }
    public void ShowWindow() => Show();
    public void CloseWindow() => Close();

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);

        // Make sure that closing this window will begin the process of closing the application.
        Application.Current.Shutdown();
    }

    INavigationView INavigationWindow.GetNavigation()
    {
        throw new NotImplementedException();
    }
}

public partial class MainWindowViewModel : ObservableObject
{
    private bool _isInitialized = false;

    [ObservableProperty]
    private string _applicationTitle = string.Empty;

    [ObservableProperty]
    private ObservableCollection<object> _navigationItems = [];

    [ObservableProperty]
    private ObservableCollection<object> _navigationFooter = [];

    public MainWindowViewModel()
    {
        if (!_isInitialized)
        {
            InitializeViewModel();
        }
    }

    private void InitializeViewModel()
    {
        ApplicationTitle = "PZToolBox";

        var item = new NavigationViewItem()
        {
            Icon = new SymbolIcon { Symbol = SymbolRegular.Home24 },
            TargetPageType = typeof(HomePage),
        };
        Binding myBinding = new Binding(Translations.HomePage);

        NavigationItems = [.. Routes.Pages.SkipLast(1).Select(CreateNavigationItem)];

        NavigationFooter =
        [
            CreateNavigationItem(Routes.Pages.Last())
        ];

        _isInitialized = true;
    }

    private NavigationViewItem CreateNavigationItem(PageRoute route)
    {
        var pi = typeof(Translations).GetProperty(route.Name);
        var item = new NavigationViewItem()
        {
            Content = pi?.GetValue(null) ?? route.Name,
            Icon = route.Icon,
            TargetPageType = route.PageType,
        };

        
        Translations.StaticPropertyChanged += (sender, args) =>
        {
            if (args.PropertyName == route.Name)
            {
                item.Content = pi?.GetValue(null) ?? route.Name;
            }
        };

        return item;
    }
}
