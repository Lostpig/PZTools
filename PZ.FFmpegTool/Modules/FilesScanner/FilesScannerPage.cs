using Avalonia.Platform.Storage;
using Avalonia.Styling;
using PZ.FFmpegTool.Modules.Shared;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using System.Reactive.Subjects;
using LD = PZ.Localization.FilesScanner;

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
                        PzText(() => LD.Directory).Align(Aligns.VCenter).Col(0),
                        PzTextBox(Model.Source).IsReadOnly(true).Col(1),
                        PzButton(() => LD.ChooseDirectory).Width(120)
                            .Col(2).OnClick(_ => Model.ChooseDirectory())
                    ),
                PzGrid(cols: "*, auto")
                    .ColumnSpacing(8)
                    .Children(
                        PzButton(() => LD.Scan).Width(120)
                            .Col(1).OnClick(_ => Model.ScanDirectory())
                    )
            );

        return PzBorder(bottom: 1)
            .Padding(16)
            .Child(content);
    }
    private Grid BuildResultPanel()
    {
        return PzGrid(rows: "auto, *")
        .Children(
            PzGrid(cols: "80, 200, *, 200").Row(0)
            .Classes("ListRowHeader")
            .Children(
                PzText(() => LD.Index).Col(0),
                PzText(() => LD.FileName).Col(1),
                PzText(() => LD.FullPath).Col(2),
                PzText(() => LL.Base.Operation).Col(3)
            ),
            new ScrollViewer().Row(1)
            .Content(
                new ItemsControl()
                .ItemsPanel(VStackPanel(Aligns.HStretch).Spacing(5))
                .ItemsSourceEx(Model.Results)
                .ItemTemplate<ScanResult, ItemsControl>(ItemTemplate)
            )
        );

        Grid ItemTemplate(ScanResult item)
        {
            return PzGrid(cols: "80, 200, *, 200")
                .Classes("ListRow")
                .Children(
                    PzText(item.Index.ToString()).Col(0),
                    PzText(item.FileName).Col(1),
                    PzText(item.FilePath).Col(2),
                    HStackPanel(Aligns.HCenter).Col(3)
                    .Spacing(10).Children(
                        IconButton(MIcon.Add).OnClick(_ => Model.AddTask(item))
                    )
                );
        }
    }
    protected override Control Build()
    {
        return PzGrid(rows: "auto, *")
            .RowSpacing(8)
            .Children(
                BuildInputPanel().Row(0),
                BuildResultPanel().Row(1)
            );
    }
}

internal record ScanResult(int Index, string FilePath)
{
    public string Extension => Path.GetExtension(FilePath).ToLower();
    public string FileName => Path.GetFileName(FilePath);
}
internal sealed class FilesScannerPageModel(NotificationService Notification) : PZPageModel
{
    public BehaviorSubject<string?> Source { get; init; } = new("");
    public ReactiveList<ScanResult> Results { get; init; } = [];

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
            Notification.Error(LD.MSG_DirNotChoose);
            return;
        }
        if (!Directory.Exists(Source.Value))
        {
            Notification.Error(LD.MSG_DirNotExists);
            return;
        }

        var files = Directory.GetFiles(Source.Value, "*", SearchOption.AllDirectories);
        var result = new Dictionary<string, int>();

        Results.ReplaceAll(files.Select((file, index) => new ScanResult(index + 1, file)));
    }

    public void AddTask(ScanResult item)
    {
        // Implementation for adding task
    }
}
