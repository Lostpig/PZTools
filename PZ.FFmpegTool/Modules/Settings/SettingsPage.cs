using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using PZ.FFmpegTool.Modules.Shared;
using PZ.FFmpegTool.Services;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using System.Reactive.Subjects;
using LD = PZ.Localization.Settings;

namespace PZ.FFmpegTool.Modules.Settings;

internal sealed class SettingsPage(SettingsPageModel Model, TranslateService Translate) : PZPage
{
    protected override StyleGroup? BuildStyles() => [
        new StyleGroup(s => s.Class("Settings").Descendant())
        {
            new Style<TextBlock>(s => s.Class("Label"))
                .Width(150)
                .VerticalAlignment(Avalonia.Layout.VerticalAlignment.Center)
                .TextAlignment(TextAlignment.Right),
        }
    ];
    private static readonly string[] ThemeNames = ["default", "dark", "light"];

    protected override IEnumerable<IDisposable> WhenActivate()
    {
        Model.Activate();
        UpdateState();

        return base.WhenActivate();
    }

    private Border BuildSettingItems()
    {
        var content = VStackPanel()
            .Spacing(12)
            .Classes("Settings")
            .Children(
                HStackPanel().Spacing(16)
                .Children(
                    PzText(() => LL.Base.Language, "Label"),
                    new ComboBox().Width(200).Cell(1, 0)
                    .ItemsSource(() => Translate.Languages)
                    .ItemTemplate<LanguageItem, ComboBox>(l => PzText(l?.Name ?? ""))
                    .SelectedValue(() => Model.CurrentLanguge)
                    .OnSelectionChanged(Model.SelectLanguage)
                ),
                HStackPanel().Spacing(16)
                .Children(
                    PzText(() => LL.Base.Theme, "Label"),
                    new ComboBox().Width(200).Cell(1, 1)
                    .ItemsSource(() => ThemeNames)
                    .SelectedValue(() => Model.CurrentTheme)
                    .OnSelectionChanged(Model.SelectTheme)
                ),
                HStackPanel().Spacing(16)
                .Children(
                    PzText(() => LD.FfmpegPath, "Label"),
                    PzTextBox(Model.FfmpegPath).Width(240).IsReadOnly(true),
                    PzButton(() => LD.Choose).OnClick(_ => Model.ChooseFfmpegPath())
                )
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
                HStackPanel()
                .Spacing(16)
                .Children(
                    PzButton(() => LD.Variants, "H4").OnClick(_ => Model.ShowVariants()),
                    PzButton(() => LD.OpenLogDir).Width(150).OnClick(_ => Model.OpenLogDir())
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
    public BehaviorSubject<string?> FfmpegPath { get; private set; } = new("");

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
        var ffPath = Variants.GetVariant(VariantFields.FfmpegPath);
        FfmpegPath.OnNext(ffPath);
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
    public async void ChooseFfmpegPath()
    {
        var result = await WindowStorage.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = LD.FfmpegPath,
            FileTypeFilter = [new("ffmpeg.exe") { Patterns = ["ffmpeg.exe"] }],
            AllowMultiple = false,
        });

        if (result.Count > 0)
        {
            var p = result[0].Path.LocalPath;
            var filename = Path.GetFileName(p);
            if (filename != "ffmpeg.exe")
            {
                _ = Dialog.Alert(LD.MSG_NotFfmpegexe);
                return;
            }

            Variants.SetVariant(VariantFields.FfmpegPath, p);
            FfmpegPath.OnNext(p);
        }
    }
    public void OpenLogDir()
    {
        var path = LogService.LogDirPath;
        if (path is not null && System.IO.Directory.Exists(path))
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true,
                Verb = "open"
            });
        }
    }
}
