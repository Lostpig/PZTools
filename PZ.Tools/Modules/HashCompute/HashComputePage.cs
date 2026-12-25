using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared.Service;
using PZ.Tools.Modules.Shared;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using LD = PZ.Localization.HashCompute;

namespace PZ.Tools.Modules.HashCompute;

internal sealed class HashComputePage(HashComputePageModel Model) : PZPage
{
    public static readonly string[] Modes = ["Text", "File"];
    public static readonly string[] Hashes = ["MD5", "SHA1", "SHA256", "SHA512", "ALL"];
    public static string ModeText(string mode)
    {
        return mode switch
        {
            "Text" => LD.Text,
            "File" => LD.File,
            _ => mode
        };
    }

    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();
    private Border BuildInputPanel()
    {
        var content = VStackPanel()
            .Height(240)
            .Spacing(8)
            .Children(
                new TabStrip()
                    .Theme(StaticResource<ControlTheme>("ScrollLineTabStrip"))
                    .ItemsSource(() => Modes)
                    .ItemTemplate<string, TabStrip>(s => PzText(ModeText(s)))
                    .SelectedValue(() => Model.Mode.Value)
                    .OnSelectionChanged(Model.OnSelectMode),
                PzGrid(cols: "150, *").IsVisible(Model.Mode.Select(s => s == "Text"))
                    .RowSpacing(8).ColumnSpacing(8)
                    .Children(
                        PzText(() => LD.Text).Col(0),
                        PzTextBox(Model.InputText).Col(1)
                            .Height(160)
                            .Classes("TextArea")
                    ),
                PzGrid(cols: "150, *, auto").IsVisible(Model.Mode.Select(s => s == "File"))
                    .RowSpacing(8).ColumnSpacing(8)
                    .Height(160)
                    .Children(
                        PzText(() => LD.File).Col(0),
                        PzTextBox(Model.InputFile).Align(Aligns.Top).IsReadOnly(true).Col(1),
                        PzButton(() => LD.ChooseFile).Align(Aligns.Top).Col(2).OnClick(_ => Model.ChooseFile())
                    ),
                PzGrid(cols: "150, 300, *, auto")
                    .RowSpacing(8).ColumnSpacing(8)
                    .Children(
                        PzText(() => LD.HashAlgorithm).Align(Aligns.VCenter).Col(0),
                        new ComboBox().Col(1)
                            .ItemsSource(Hashes)
                            .ItemTemplate<string, ComboBox>(s => PzText(s))
                            .SelectedValue(() => Model.Hash.Value)
                            .OnSelectionChanged(Model.OnSelectHash),
                        PzButton(() => LD.Compute).Align(Aligns.Right).Col(3).OnClick(_ => Model.ComputeHash())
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
                        PzText(() => LD.HashAlgorithm).Col(0).TextAlignment(TextAlignment.Left),
                        PzText(() => LD.Result).Col(1)
                    ),
                    new ItemsControl()
                    .Dock(Dock.Bottom)
                    .ItemsPanel(VStackPanel(Aligns.HStretch).Spacing(5))
                    .ItemsSourceEx(Model.Results)
                    .ItemTemplate<HashResult, ItemsControl>(ItemTemplate)
                )


            );

       static Grid ItemTemplate(HashResult item)
        {
            return PzGrid(cols: "200, 1*")
                .Classes("ListRow")
                .Children(
                    PzText(item.Name).Col(0),
                    PzSLText(item.Hex).Col(1)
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

internal sealed class HashComputePageModel(NotificationService Notification, DialogService Dialog) : PZPageModel
{
    public BehaviorSubject<string?> InputText { get; init; } = new("");
    public BehaviorSubject<string?> InputFile { get; init; } = new("");
    public BehaviorSubject<string> Mode { get; init; } = new("Text");
    public BehaviorSubject<string> Hash { get; init; } = new("MD5");
    public ReactiveList<HashResult> Results { get; init; } = new();

    public void OnSelectMode(SelectionChangedEventArgs e)
    {
        if (e.Source is SelectingItemsControl c && c.SelectedValue is string s)
        {
            Mode.OnNext(s);
        }
    }
    public void OnSelectHash(SelectionChangedEventArgs e)
    {
        if (e.Source is SelectingItemsControl c && c.SelectedValue is string s)
        {
            Hash.OnNext(s);
        }
    }
    public async void ChooseFile()
    {
        var result = await WindowStorage.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = "Choose",
            AllowMultiple = false,
        });

        if (result.Count >= 1)
        {
           InputFile.OnNext(result[0].Path.LocalPath);
        }
    }
    public void ComputeHash()
    {
        if (Mode.Value == "Text")
        {
            TextHash();
        }
        else if (Mode.Value == "File")
        {
            _ = FileHash();
        }
    }

    private void TextHash()
    {
        var text = InputText.Value ?? "";
        if (string.IsNullOrEmpty(text))
        {
            Notification.Error(LD.MSG_TextEmpty);
            return;
        }

        var hash = Hash.Value;
        var result = HashUtils.ComputeTextHash(text, hash);
        Results.ReplaceAll(result);
        Notification.Success(LD.MSG_HashTaskComplete);
    }
    private async Task FileHash()
    {
        var filePath = InputFile.Value ?? "";
        if (string.IsNullOrEmpty(filePath))
        {
            Notification.Error(LD.MSG_FileNotChoose);
            return;
        }

        var progressDialog = new ProgressDialog(LD.HashComputing);
        var startTime = DateTime.Now;
        Progress<(long, long)> progress = new(value =>
        {
            var perc = value.Item1 * 100.0 / value.Item2;
            var duration = DateTime.Now - startTime;
            progressDialog.Percent.OnNext(perc);
            progressDialog.Duration.OnNext(duration);
            progressDialog.Infomation.OnNext($"{perc:f1} %");
        });

        bool isComplete = false;
        var cts = new CancellationTokenSource();
        var ct = cts.Token;
        var dialogTask = Dialog.ShowDialog(progressDialog);

        _ = dialogTask.ContinueWith((res) =>
        {
            if (!isComplete) cts.Cancel();
        });

        var hash = Hash.Value;
        var result = await Task.Run(() =>
        {
            return HashUtils.ComputeFileHash(filePath, hash, progress, ct);
        }, cts.Token);
        isComplete = true;

        if (!ct.IsCancellationRequested)
        {
            progressDialog.Complete();
        }
        else
        {
            Notification.Warning(LD.MSG_HashTaskCanceled);
        }

        Results.ReplaceAll(result ?? []);
        Notification.Success(LD.MSG_HashTaskComplete);
    }
}
