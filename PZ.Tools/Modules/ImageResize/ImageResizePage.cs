using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using PZ.RxAvalonia.Reactive;
using PZ.Tools.Extensions;
using PZ.Tools.Modules.Shared;
using PZ.Tools.Services;
using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace PZ.Tools.Modules.ImageResize;

internal sealed class ImageResizePage(ImageResizePageModel Model) : PZPage
{
    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();

    private TabStrip BuildTabs()
    {
        return new TabStrip()
            .Theme(StaticResource<ControlTheme>("ScrollLineTabStrip"))
            .ItemsSource(() => Enum.GetValues<ResizeTaskMode>())
            .ItemTemplate<ResizeTaskMode, TabStrip>(s => PzText(ResizeTask.ModeText(s)))
            .SelectedValue(() => Model.Mode.Value)
            .OnSelectionChanged(Model.OnSelectMode);
    }
    private Border BuildSingleFilePanel()
    {
        return new Border()
            .Child(
                PzGrid(cols: "150, *, auto", rows: "auto, auto")
                    .RowSpacing(8).ColumnSpacing(8)
                    .Children(
                        PzText(() => LD.File).Align(Aligns.VCenter).Cell(0, 0),
                        PzTextBox(Model.File).IsReadOnly(true).Cell(1, 0),
                        PzButton(() => LD.ChooseFile).Width(100).Cell(2, 0).OnClick(_ => Model.ChooseFile()),
                        PzText(() => LD.Output).Align(Aligns.VCenter).Cell(0, 1),
                        PzTextBox(Model.OutputFile).IsReadOnly(true).Cell(1, 1),
                        PzButton(() => LD.ChooseOutput).Width(100).Cell(2, 1).OnClick(_ => Model.ChooseOutputFile())
                    )
            );
    }
    private Border BuildDirectoryPanel()
    {
        return new Border()
            .Child(
                PzGrid(cols: "150, *, auto", rows: "auto, auto")
                    .RowSpacing(8).ColumnSpacing(8)
                    .Children(
                        PzText(() => LD.Directory).Align(Aligns.VCenter).Cell(0, 0),
                        PzTextBox(Model.Directory).IsReadOnly(true).Cell(1, 0),
                        PzButton(() => LD.ChooseDirectory).Width(100).Cell(2, 0).OnClick(_ => Model.ChooseDirectory()),
                        PzText(() => LD.Output).Align(Aligns.VCenter).Cell(0, 1),
                        PzTextBox(Model.OutputDirectory).IsReadOnly(true).Cell(1, 1),
                        PzButton(() => LD.ChooseOutput).Width(100).Cell(2, 1).OnClick(_ => Model.ChooseOutputDirectory())
                    )
            );
    }
    private Border BuildOptionsPanel()
    {
        var content = PzGrid(cols: "150, *", rows: "auto, auto, auto, auto, auto")
            .RowSpacing(8).ColumnSpacing(8)
            .Children(
                PzText(() => LD.Format).Align(Aligns.VCenter).Cell(0, 0),
                new ComboBox().Cell(1, 0)
                    .Width(300)
                    .ItemsSource(() => Enum.GetValues<ImageResizerFormat>())
                    .ItemTemplate<ImageResizerFormat, ComboBox>(s => PzText(s.ToString()))
                    .SelectedValueEx(Model.Format),
                PzText(() => LD.Quality).Align(Aligns.VCenter).Cell(0, 1),
                new NumericUpDown().Cell(1, 1)
                    .Width(300).Align(Aligns.Left)
                    .Minimum(1).Maximum(100)
                    .ValueEx(Model.Quality),
                PzText(() => LD.MaxSize).Align(Aligns.VCenter).Cell(0, 2),
                new NumericUpDown().Cell(1, 2)
                    .Width(300).Align(Aligns.Left)
                    .Minimum(0).Maximum(65536)
                    .ValueEx(Model.MaxSize),
                PzText(() => LD.LossLess).Align(Aligns.VCenter).Cell(0, 3),
                new CheckBox().Cell(1, 3)
                    .IsCheckedEx(Model.Lossless),
                new DockPanel().Cell(0, 4).ColSpan(2)
                    .LastChildFill(false)
                    .HorizontalSpacing(8)
                    .Children(
                        PzButton(() => LD.AddTask, "Tertiary").Dock(Dock.Left).OnClick(_ => Model.AddTask()),
                        PzButton(() => LD.StartAll).Dock(Dock.Right).OnClick(_ => Model.StartAll()),
                        PzButton(() => LD.StopAll, "Danger").Dock(Dock.Right).OnClick(_ => Model.StopAll())
                    )
            );

        return new Border()
            .Margin(0, 25).Padding(8)
            .BorderThickness(1)
            .BorderBrush(StaticColor("SemiColorBorder"))
            .CornerRadius(8)
            .Child(content);
    }

    private readonly string ListCols = "200, 1*, 120, 120, 200";
    private DockPanel BuildTaskListPanel()
    {
        return new DockPanel()
            .Children(
                PzGrid(cols: ListCols)
                .Dock(Dock.Top)
                .Classes("ListRowHeader")
                .Children(
                    PzText(() => LD.AddTime).Col(0).TextAlignment(TextAlignment.Left),
                    PzText(() => $"{LD.Source} / {LD.Destination}").Col(1),
                    PzText(() => LD.State).Col(2),
                    PzText(() => LD.Duration).Col(3),
                    PzText(() => LD.Action).Col(4).Align(Aligns.HCenter)
                ),
                new ScrollViewer()
                .Dock(Dock.Bottom)
                .Content(
                    new ItemsControl()
                    .ItemsPanel(VStackPanel(Aligns.HStretch).Spacing(5))
                    .ItemsSourceEx(Model.Tasks)
                    .ItemTemplate<ResizeTask, ItemsControl>(ListItemTemplate)
                )
            );
    }
    private Grid ListItemTemplate(ResizeTask item)
    {
        var stateClass = item.State switch
        {
            ResizeTaskState.Wait => "Tertiary",
            ResizeTaskState.Ready => "Secondary",
            ResizeTaskState.Running => "Warning",
            ResizeTaskState.Complete => "Success",
            ResizeTaskState.Error => "Danger",
            _ => ""
        };
        var stateText = ResizeTask.StateText(item.State);

        return PzGrid(cols: ListCols)
            .Classes("ListRow")
            .Children(
                PzText(item.CreateTime.ToString("yyyy-MM-dd HH:mm:ss")).Col(0),
                VStackPanel(Aligns.VCenter).Col(1)
                    .Children(
                        PzText(item.Source),
                        PzText(item.Dest)
                    ),
                VStackPanel(Aligns.VCenter).Col(2)
                    .Children(
                        PzText(stateText).Classes(stateClass),
                        PzText($"{item.ResizedCount} / {item.FilesCount}")
                    ),
                PzText($"{item.Duration():hh\\:mm\\:ss}").Col(3),
                HStackPanel(Aligns.HCenter).Col(4).Spacing(10).Children(
                        IconButton(MIcon.Play, classes: "Success")
                            .IsVisible(item.State == ResizeTaskState.Wait)
                            .OnClick(_ => Model.Start(item)),
                        IconButton(MIcon.Stop, classes: "Danger")
                            .IsVisible(item.State == ResizeTaskState.Ready || item.State == ResizeTaskState.Running)
                            .OnClick(_ => Model.Stop(item)),
                        IconButton(MIcon.Details).OnClick(_ => ViewTask(item)),
                        IconButton(MIcon.Delete, classes: "Danger")
                            .IsEnabled(item.State != ResizeTaskState.Ready && item.State != ResizeTaskState.Running)
                            .OnClick(_ => Model.DeleteTask(item))
                    )
            );
    }
    protected override Control Build()
    {
        return VStackPanel()
            .Spacing(8)
            .Children(
                BuildTabs(),
                BuildSingleFilePanel().IsVisible(Model.Mode.Select(m => m == ResizeTaskMode.SingleFile)),
                BuildDirectoryPanel().IsVisible(Model.Mode.Select(m => m == ResizeTaskMode.Directory)),
                BuildOptionsPanel(),
                BuildTaskListPanel()
            );
    }
    public static void ViewTask(ResizeTask task)
    {
        var content = new TaskDetailDialog(task);
        _ = PzDialogManager.ShowDialog(content);
    }
}

internal sealed class ImageResizePageModel : PZPageModel
{
    public BehaviorSubject<ResizeTaskMode> Mode { get; init; } = new(ResizeTaskMode.SingleFile);
    public BehaviorSubject<string?> File { get; init; } = new("");
    public BehaviorSubject<string?> Directory { get; init; } = new("");
    public BehaviorSubject<string?> OutputFile { get; init; } = new("");
    public BehaviorSubject<string?> OutputDirectory { get; init; } = new("");

    public BehaviorSubject<ImageResizerFormat> Format { get; init; } = new(ImageResizerFormat.Jpeg);
    public BehaviorSubject<int> Quality { get; init; } = new(80);
    public BehaviorSubject<int> MaxSize { get; init; } = new(8192);
    public BehaviorSubject<bool> Lossless { get; init; } = new(false);

    public ReactiveList<ResizeTask> Tasks { get; init; } = new();

    private readonly NotificationService Notification;
    public ImageResizePageModel(NotificationService notification)
    {
        Notification = notification;
        UpdateListTimer.Elapsed += UpdateListTimer_Elapsed;
    }

    public void OnSelectMode(SelectionChangedEventArgs e)
    {
        if (e.Source is SelectingItemsControl c && c.SelectedValue is ResizeTaskMode s)
        {
            Mode.OnNext(s);
        }
    }
    public async void ChooseFile()
    {
        var result = await WindowStorage.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = "Choose",
            FileTypeFilter = [new("image file") { Patterns = ["*.jpg", "*.jpeg", "*.png"] }],
            AllowMultiple = false,
        });

        if (result.Count >= 1)
        {
            File.OnNext(result[0].Path.LocalPath);
        }
    }
    public async void ChooseOutputFile()
    {
        var result = await WindowStorage.SaveFilePickerAsync(new FilePickerSaveOptions()
        {
            Title = "Choose",
            FileTypeChoices = [new("image file") { Patterns = ["*.jpg", "*.jpeg", "*.png", "*.webp"] }],
        });
        if (result != null)
        {
            OutputFile.OnNext(result.Path.LocalPath);
        }
    }
    public async void ChooseDirectory()
    {
        var result = await WindowStorage.OpenFolderPickerAsync(new FolderPickerOpenOptions()
        {
            Title = "Choose",
        });

        if (result.Count >= 1)
        {
            Directory.OnNext(result[0].Path.LocalPath);
        }
    }
    public async void ChooseOutputDirectory()
    {
        var result = await WindowStorage.OpenFolderPickerAsync(new FolderPickerOpenOptions()
        {
            Title = "Choose",
        });
        if (result.Count >= 1)
        {
            OutputDirectory.OnNext(result[0].Path.LocalPath);
        }
    }
    public void AddTask()
    {
        string source;
        string dest;

        if (Mode.Value == ResizeTaskMode.SingleFile)
        {
            if (string.IsNullOrWhiteSpace(File.Value))
            {
                Notification.Error(LD.MSG_FileNotChoose);
                return;
            }

            if (string.IsNullOrWhiteSpace(OutputFile.Value))
            {
                Notification.Error(LD.MSG_OutputNotChoose);
                return;
            }

            source = File.Value;
            dest = OutputFile.Value;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(Directory.Value))
            {
                Notification.Error(LD.MSG_DirNotChoose);
                return;
            }
            if (string.IsNullOrWhiteSpace(OutputDirectory.Value))
            {
                Notification.Error(LD.MSG_OutputNotChoose);
                return;
            }

            source = Directory.Value;
            dest = OutputDirectory.Value;
        }

        var task = new ResizeTask(Mode.Value, source, dest, Format.Value, Quality.Value, MaxSize.Value, Lossless.Value);
        Tasks.Add(task);
    }
    public async void DeleteTask(ResizeTask task)
    {
        if (task.State == ResizeTaskState.Ready || task.State == ResizeTaskState.Running)
        {
            return;
        }

        var confirm = PzDialogManager.DeleteConfirmDialog();
        var res = await PzDialogManager.ShowDialog(confirm);

        if (PzDialogManager.IsSureResult(res.Result))
        {
            Tasks.Remove(task);
        }
    }

    private bool IsRunning => Tasks.Any(t => t.State == ResizeTaskState.Running);
    private readonly System.Timers.Timer UpdateListTimer = new(500);
    private void UpdateListTimer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        Tasks.ForceNext(ChangedType.Replace, 0, 0);
        if (!IsRunning) UpdateListTimer.Stop();
    }
    public void StartAll()
    {
        foreach (var t in Tasks) t.Ready();
        ExcuteTask();
    }
    public void StopAll()
    {
        foreach (var task in Tasks)
        {
            task.Cancel();
        }
    }
    public void Start(ResizeTask task)
    {
        task.Ready();
        ExcuteTask();
    }
    public void Stop(ResizeTask task)
    {
        task.Cancel();
    }

    private async void ExcuteTask()
    {
        if (IsRunning) return;

        var task = Tasks.First(t => t.State == ResizeTaskState.Ready);
        if (task is null)
        {
            if (UpdateListTimer.Enabled) UpdateListTimer.Stop();
            return;
        }

        if (!UpdateListTimer.Enabled) UpdateListTimer.Start();
        if (task.Mode == ResizeTaskMode.SingleFile)
        {
            await Task.Run(() => ConvertFile(task));
        }
        else
        {
            await ConvertDirectory(task);
        }
        ExcuteTask();
    }
    private static void ConvertFile(ResizeTask task)
    {
        if (!System.IO.File.Exists(task.Source))
        {
            task.Error(LD.MSG_FileNotExists);
            return;
        }

        var resizer = new ImageResizer(task.Format, task.Quality, task.MaxSize, task.Lossless);
        var output = task.Dest;
        output = Path.ChangeExtension(output, resizer.Extension);
        if (System.IO.File.Exists(output))
        {
            task.Error(LD.MSG_FileAlreadyExists);
            return;
        }

        try
        {
            task.Start(1, null);
            resizer.Resize(task.Source, task.Dest);
            task.Progress(1);
            task.Complete();
        }
        catch(Exception ex)
        {
            task.Error(ex.Message);
        }
    }
    private static async Task ConvertDirectory(ResizeTask task)
    {
        if (!System.IO.Directory.Exists(task.Source))
        {
            task.Error(LD.MSG_DirNotExists);
            return;
        }

        try
        {
            var imgs = ScanImageFiles(task.Source);
            if (!imgs.Any())
            {
                task.Error(LD.MSG_NoImagesFound);
                return;
            }

            using var cts = new CancellationTokenSource();
            var ct = cts.Token;
            IProgress<int> progress = new Progress<int>(task.Progress);

            task.Start(imgs.Count(), () => cts.Cancel());
            await Task.Run(() =>
            {
                var resizer = new ImageResizer(task.Format, task.Quality, task.MaxSize, task.Lossless);
                int count = 0;
                int total = imgs.Count();
                foreach (var img in imgs)
                {
                    if (ct.IsCancellationRequested) break;

                    var retativePath = Path.GetRelativePath(task.Source, img);
                    var outputPath = Path.Combine(task.Dest, retativePath);
                    resizer.Resize(img, outputPath);

                    count++;
                    progress.Report(count);
                }
            }, cts.Token);
            task.Complete();
        }
        catch (Exception ex)
        {
            task.Error(ex.Message);
        }
    }
    private static IEnumerable<string> ScanImageFiles(string dir)
    {
        var files = System.IO.Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
        return files.Where(f => ImageResizer.IsImageFile(f));
    }
}
