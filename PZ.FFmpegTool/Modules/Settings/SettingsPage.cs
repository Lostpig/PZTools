using Avalonia.Styling;
using PZ.FFmpegTool.Modules.Shared;
using PZ.FFmpegTool.Services;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using LD = PZ.Localization.Settings;

namespace PZ.FFmpegTool.Modules.Settings;

internal sealed class SettingsPage(SettingsPageModel Model, TranslateService Translate) : PZPage
{
    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();

    private static readonly string[] ThemeNames = ["default", "dark", "light"];

    protected override IEnumerable<IDisposable> WhenActivate()
    {
        Model.Activate();
        UpdateState();

        return base.WhenActivate();
    }

    private Border BuildSettingItems()
    {
        var content = PzGrid(cols: "150, *", rows: "auto, auto")
            .RowSpacing(8)
            .Children(
                PzText(() => LL.Base.Language).Cell(0, 0),
                new ComboBox().Width(200).Cell(1, 0)
                    .ItemsSource(() => Translate.Languages)
                    .ItemTemplate<LanguageItem, ComboBox>(l => PzText(l?.Name ?? ""))
                    .SelectedValue(() => Model.CurrentLanguge)
                    .OnSelectionChanged(Model.SelectLanguage),
                PzText(() => LL.Base.Theme).Cell(0, 1),
                new ComboBox().Width(200).Cell(1, 1)
                    .ItemsSource(() => ThemeNames)
                    .SelectedValue(() => Model.CurrentTheme)
                    .OnSelectionChanged(Model.SelectTheme)
            );

        return new Border()
            .BorderThickness(0, 0, 0, 1)
            .BorderBrush(StaticColor("SemiColorBorder"))
            .Padding(16)
            .Child(
                VStackPanel().Children(
                    PzText(() => LL.Pages.Settings, "H4")
                        .Theme(StaticResource<ControlTheme>("TitleTextBlock"))
                        .Margin(0, 16),
                    content
                )
            );
    }
    private Border BuildVariantsPanel()
    {
        return new Border()
            .Padding(16)
            .Child(
                HStackPanel().Children(
                    PzButton(() => LD.Variants, "H4").OnClick(_ => Model.ShowVariants())
                )
            );
    }
    protected override Control Build()
    {
        return PzGrid(rows: "auto, auto")
            .RowSpacing(8)
            .Children(
                BuildSettingItems().Row(0),
                BuildVariantsPanel().Row(1)
            );
    }

}

internal sealed class SettingsPageModel(TranslateService Translate, VariantsService Variants, DialogService Dialog) : PZPageModel
{
    public LanguageItem? CurrentLanguge { get; private set; }
    public string CurrentTheme { get; private set; } = "default";

    private static string GetThemeName()
    {
        if (App.RequestedThemeVariant == ThemeVariant.Dark) return "dark";
        if (App.RequestedThemeVariant == ThemeVariant.Light) return "light";
        return "default";
    }
    public void Activate()
    {
        CurrentLanguge = Translate.Current;
        CurrentTheme = GetThemeName();
    }
    public void SelectLanguage(SelectionChangedEventArgs e)
    {
        e.Handled = true;
        var value = e.ValueObj<LanguageItem>();
        if (value != null && value != CurrentLanguge)
        {
            CurrentLanguge = value;
            Variants.SetVariant(VariantFields.Language, value.Value);
            Task.Run(() =>
            {
                Thread.Sleep(150);
                Translate.ChangeLanguage(value.Value);
            });
        }
    }
    public void SelectTheme(SelectionChangedEventArgs e)
    {
        e.Handled = true;
        var value = e.ValueObj<string>();

        if (value != null)
        {

            App.RequestedThemeVariant = value switch
            {
                "dark" => ThemeVariant.Dark,
                "light" => ThemeVariant.Light,
                _ => ThemeVariant.Default,
            };
            Variants.SetVariant(VariantFields.Theme, value);
        }
    }
    public async void ShowVariants()
    {
        await Dialog.ShowDialog(new VariantsDialog(Variants));
    }
}
