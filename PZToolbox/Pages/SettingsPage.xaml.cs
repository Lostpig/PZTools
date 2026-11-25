using System.Reflection;
using System.Windows.Controls;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Wpf.Ui.Appearance;
using PZToolBox.Common;
using PZToolBox.Services;
using PZToolBox.Modules;
using Wpf.Ui.Abstractions.Controls;

namespace PZToolBox.Pages;

/// <summary>
/// SettingsPage.xaml 的交互逻辑
/// </summary>
public partial class SettingsPage : INavigableView<SettingsPageViewModel>
{
    public SettingsPageViewModel ViewModel { get; }
    public SettingsPage(SettingsPageViewModel vm)
    {
        InitializeComponent();
        ViewModel = vm;
        DataContext = this;
    }
}

public partial class SettingsPageViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _selectedLanguage = "zh";

    [ObservableProperty]
    private ApplicationTheme _selectedTheme = ApplicationTheme.Unknown;

    [ObservableProperty]
    private string _appVersion = string.Empty;

    public List<LanguageItem> Languages => TranslationsManager.Languages;

    private SettingsService _service;
    private bool _isInitialized = false;

    public SettingsPageViewModel(SettingsService service)
    {
        _service = service;
        // InitializeViewModel();
    }

    public override void OnNavigatedTo()
    {
        if (!_isInitialized)
        {
            InitializeViewModel();
        }
    }

    private void InitializeViewModel()
    {
        SelectedTheme = ApplicationThemeManager.GetAppTheme();
        AppVersion = $"{GetAssemblyVersion()}";
        SelectedLanguage = _service.Language;

        ApplicationThemeManager.Changed += OnThemeChanged;

        _isInitialized = true;
    }

    private void OnThemeChanged(ApplicationTheme currentApplicationTheme, Color systemAccent)
    {
        // Update the theme if it has been changed elsewhere than in the settings.
        if (SelectedTheme != currentApplicationTheme)
        {
            SelectedTheme = currentApplicationTheme;
        }
    }

    private static string GetAssemblyVersion()
    {
        return Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty;
    }

    partial void OnSelectedLanguageChanged(string? oldValue, string newValue)
    {
        _service.Language = newValue;
        TranslationsManager.ChangeLanguage(newValue);
    }
}
