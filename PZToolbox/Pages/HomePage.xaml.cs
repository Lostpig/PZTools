using CommunityToolkit.Mvvm.ComponentModel;
using PZToolBox.Common;
using Wpf.Ui.Abstractions.Controls;

namespace PZToolBox.Pages;

/// <summary>
/// HomePage.xaml 的交互逻辑
/// </summary>
public partial class HomePage : INavigableView<HomePageViewModel>
{
    public HomePageViewModel ViewModel { get; }
    public HomePage(HomePageViewModel vm)
    {
        InitializeComponent();
        ViewModel = vm;
        DataContext = this;
    }
}

public partial class HomePageViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _appVersion = string.Empty;

    public HomePageViewModel()
    {
        AppVersion = $"{GetAssemblyVersion()}";
    }
    private string GetAssemblyVersion()
    {
        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        return assembly.GetName().Version?.ToString() ?? "Unknown Version";
    }
}
