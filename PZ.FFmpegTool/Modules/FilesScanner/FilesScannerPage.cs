using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using PZ.FFmpegTool.Modules.Shared;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using System.Reactive.Subjects;

namespace PZ.FFmpegTool.Modules.FilesScanner;

internal sealed class FilesScannerPage(FilesScannerPageModel Model) : PZPage
{
    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();
    private Border BuildInputPanel()
    {
        var content = VStackPanel()
            .Spacing(8)
            .Children(
                PzGrid(cols: "150, *, auto")
                    .ColumnSpacing(8)
                    .Children(
                        PzText(() => LL.Feat.Directory).Align(Aligns.VCenter).Col(0),
                        PzTextBox(Model.Source).IsReadOnly(true).Col(1),
                        PzButton(() => LL.Feat.ChooseDirectory).Col(2).OnClick(_ => Model.ChooseDirectory())
                    ),
                PzGrid(cols: "*, auto")
                    .ColumnSpacing(8)
                    .Children(
                        PzButton(() => LL.Feat.Scan).Align(Aligns.Right).Col(1).OnClick(_ => Model.ScanDirectory())
                    )
            );

        return new Border()
            .BorderThickness(0, 0, 0, 1)
            .BorderBrush(StaticColor("SemiColorBorder"))
            .Padding(16)
            .Child(content);
    }
    private Border BuildResultPanel()
    {
        return new Border()
            .BorderThickness(1, 1, 1, 1)
            .CornerRadius(8)
            .BorderBrush(StaticColor("SemiColorBorder"))
            .Padding(16)
            .Child(
                new DockPanel()
                .Children(
                    PzGrid(cols: "200, 1*")
                    .Dock(Dock.Top)
                    .Classes("ListRowHeader")
                    .Children(
                        PzText(() => LL.Feat.Extension).Col(0).TextAlignment(TextAlignment.Left),
                        PzText(() => LL.Feat.Count).Col(1)
                    ),
                    new ItemsControl()
                    .Dock(Dock.Bottom)
                    .ItemsPanel(VStackPanel(Aligns.HStretch).Spacing(5))
                    .ItemsSourceEx(Model.Result)
                    .ItemTemplate<KeyValuePair<string, int>, ItemsControl>(ItemTemplate)
                )


            );

        static Grid ItemTemplate(KeyValuePair<string, int> item)
        {
            return PzGrid(cols: "200, 1*")
                .Classes("ListRow")
                .Children(
                    PzText(item.Key).Col(0),
                    PzText(item.Value.ToString()).Col(1)
                );
        }
    }
    protected override Control Build()
    {
        return PzGrid(rows: "auto, auto")
            .RowSpacing(8)
            .Children(
                BuildInputPanel().Row(0),
                BuildResultPanel().Row(1)
            );
    }
}

internal sealed class FilesScannerPageModel(NotificationService Notification) : PZPageModel
{
    public BehaviorSubject<string?> Source { get; init; } = new("");
    public ReactiveList<KeyValuePair<string, int>> Result { get; init; } = [];

    public async void ChooseDirectory()
    {
        var result = await WindowStorage.OpenFolderPickerAsync(new FolderPickerOpenOptions()
        {
            Title = "Choose",
        });

        if (result.Count >= 1)
        {
            Source.OnNext(result[0].Path.LocalPath);
        }
    }
    public void ScanDirectory()
    {
        if (string.IsNullOrWhiteSpace(Source.Value))
        {
            Notification.Error(LL.Msg.DirNotChoose);
            return;
        }
        if (!Directory.Exists(Source.Value))
        {
            Notification.Error(LL.Msg.DirNotExists);
            return;
        }

        var files = Directory.GetFiles(Source.Value, "*", SearchOption.AllDirectories);
        var result = new Dictionary<string, int>();

        foreach (var f in files)
        {
            var ext = Path.GetExtension(f).ToLower();
            if (string.IsNullOrWhiteSpace(ext))
            {
                ext = "?";
            }

            if (!result.ContainsKey(ext)) result[ext] = 0;
            result[ext]++;
        }

        Result.ReplaceAll(result);
    }
}
