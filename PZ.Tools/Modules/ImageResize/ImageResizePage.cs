using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared.Components;
using PZ.RxAvalonia.Shared.Service;
using PZ.Tools.Modules.Shared;
using PZ.Tools.Services;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using LD = PZ.Localization.ImageResize;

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

    public static string ListCols { get; } = "200, 1*, 120, 120, 200";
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
                    new CachedList<TaskListItem, ResizeTask>(Model.Tasks)
                        .ItemCreator(() => new TaskListItem(Model))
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
}

internal class TaskListItem(ImageResizePageModel model) : PZComponent, IListItemComponent<ResizeTask>
{
    private ImageResizePageModel Model { get; init; } = model;
    private ResizeTask? Item { get; set; }
    private IDisposable? ChangedDisposeble { get; set; }

    public void UpdateItem(ResizeTask item)
    {
        ChangedDisposeble?.Dispose();

        Item = item;
        ChangedDisposeble = Item.Changed.Subscribe(_ => UpdateState());
        UpdateState();
    }
    public void Collapsed()
    {
        ChangedDisposeble?.Dispose();
        Item = null;
    }

    protected override Control Build()
    {
        return PzGrid(cols: ImageResizePage.ListCols)
            .Classes("ListRow")
            .Children(
                PzText(() => Item?.CreateTime.ToString("yyyy-MM-dd HH:mm:ss") ?? "").Col(0),
                VStackPanel(Aligns.VCenter).Col(1)
                    .Children(
                        PzText(() => Item?.Source ?? ""),
                        PzText(() => Item?.Dest ?? "")
                    ),
                VStackPanel(Aligns.VCenter).Col(2)
                    .Children(
                        PzText(() => Item?.StateName ?? "").ClassEx(() => Item?.State switch
                        {
                            ResizeTaskState.Stop => "Tertiary",
                            ResizeTaskState.Waiting => "Secondary",
                            ResizeTaskState.Running => "Warning",
                            ResizeTaskState.Complete => "Success",
                            ResizeTaskState.Error => "Danger",
                            _ => ""
                        }),
                        PzText(() => $"{Item?.ResizedCount ?? 0} / {Item?.FilesCount ?? 0}")
                    ),
                PzText(() => $"{Item?.Duration() ?? TimeSpan.Zero:hh\\:mm\\:ss}").Col(3),
                HStackPanel(Aligns.HCenter).Col(4).Spacing(10).Children(
                        IconButton(MIcon.Play, classes: "Success")
                            .IsVisible(() => Item?.State == ResizeTaskState.Stop)
                            .OnClick(_ => Start()),
                        IconButton(MIcon.Stop, classes: "Danger")
                            .IsVisible(() => Item?.State == ResizeTaskState.Waiting || Item?.State == ResizeTaskState.Running)
                            .OnClick(_ => Stop()),
                        IconButton(MIcon.Details).OnClick(_ => ViewTask()),
                        IconButton(MIcon.Delete, classes: "Danger")
                            .IsEnabled(() => Item?.State != ResizeTaskState.Waiting && Item?.State != ResizeTaskState.Running)
                            .OnClick(_ => DeleteTask())
                    )
            );
    }

    private void Start()
    {
        if (Item is not null)
        {
            Model.Start(Item);
        }
    }
    private void Stop()
    {
        if (Item is not null)
        {
            Model.Stop(Item);
        }
    }
    private void ViewTask()
    {
        if (Item is not null)
        {
            Model.ViewTask(Item);
        }
    }
    private void DeleteTask()
    {
        if (Item is not null)
        {
            Model.DeleteTask(Item);
        }
    }
}

internal sealed class ImageResizePageModel : PZPageModel
{
    public BehaviorSubject<ResizeTaskMode> Mode { get; init; } = new(ResizeTaskMode.SingleFile);
    public BehaviorSubject<string?> File { get; init; } = new("");
    public BehaviorSubject<string?> Directory { get; init; } = new("");
    public BehaviorSubject<string?> OutputFile { get; init; } = new("");
    public BehaviorSubject<string?> OutputDirectory { get; init; } = new("");

    public BehaviorSubject<ImageResizerFormat> Format { get; init; }
    public BehaviorSubject<int> Quality { get; init; }
    public BehaviorSubject<int> MaxSize { get; init; }
    public BehaviorSubject<bool> Lossless { get; init; }

    public ReactiveList<ResizeTask> Tasks { get; init; } = new();

    private readonly NotificationService Notification;
    private readonly DialogService Dialog;
    public ImageResizePageModel(NotificationService notification, DialogService dialog, VariantsService variants)
    {
        Notification = notification;
        Dialog = dialog;
        UpdateListTimer.Elapsed += UpdateListTimer_Elapsed;

        if (!variants.GetVariant("ImageResize.Format", out ImageResizerFormat format)) format = ImageResizerFormat.Jpeg;
        Format = new BehaviorSubject<ImageResizerFormat>(format);
        if (!variants.GetVariant("ImageResize.Quality", out int quality)) quality = 80;
        Quality = new BehaviorSubject<int>(quality);
        if (!variants.GetVariant("ImageResize.MaxSize", out int maxSize)) maxSize = 1920;
        MaxSize = new BehaviorSubject<int>(maxSize);
        if (!variants.GetVariant("ImageResize.Lossless", out bool lossless)) lossless = false;
        Lossless = new BehaviorSubject<bool>(lossless);

        Format.Subscribe(f => variants.SetVariant("ImageResize.Format", $"{(int)f}"));
        Quality.Subscribe(q => variants.SetVariant("ImageResize.Quality", $"{q}"));
        MaxSize.Subscribe(m => variants.SetVariant("ImageResize.MaxSize", $"{m}"));
        Lossless.Subscribe(l => variants.SetVariant("ImageResize.Lossless", $"{l}"));
    }
    public void ViewTask(ResizeTask task)
    {
        var content = new TaskDetailDialog(task);
        _ = Dialog.ShowDialog(content);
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
        if (task.State == ResizeTaskState.Waiting || task.State == ResizeTaskState.Running)
        {
            return;
        }

        var confirm = DialogService.DeleteConfirmDialog();
        var res = await Dialog.ShowDialog(confirm);

        if (DialogService.IsSureResult(res.Result))
        {
            Tasks.Remove(task);
        }
    }

    private bool IsRunning => Tasks.Any(t => t.State == ResizeTaskState.Running);
    private readonly System.Timers.Timer UpdateListTimer = new(500);
    private void UpdateListTimer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        // Tasks.ForceNext(ChangedType.Replace, 0, 0);
        Tasks.FirstOrDefault(t => t.State == ResizeTaskState.Running)?.Update();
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
#if DEBUG
        var provider = ApplicationContext.Current.GetInstance<ServiceProvider>();
        var variants = provider.GetRequiredService<VariantsService>();
        if (!variants.GetVariant("EnableDebug", out bool enableDebug)) enableDebug = false;
        if (enableDebug)
        {
            TestExcuteTask();
            return;
        }
#endif
        if (IsRunning) return;

        var task = Tasks.First(t => t.State == ResizeTaskState.Waiting);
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
            await Task.Run(() => ConvertDirectory(task));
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
    private static void ConvertDirectory(ResizeTask task)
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
            task.Start(imgs.Count(), () => cts.Cancel());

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
                task.Progress(count);
            }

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

    private async void TestExcuteTask()
    {
        if (IsRunning) return;

        var task = Tasks.FirstOrDefault(t => t.State == ResizeTaskState.Waiting);
        if (task is null)
        {
            if (UpdateListTimer.Enabled) UpdateListTimer.Stop();
            return;
        }

        if (!UpdateListTimer.Enabled) UpdateListTimer.Start();
        await Task.Run(() => DebugConvert(task));
        TestExcuteTask();
    }
    private void DebugConvert(ResizeTask task)
    {
        task.Start(100, null);
        for (var i = 0; i < 100; i++)
        {
            Thread.Sleep(1000);
            task.Progress(i);
            if (task.State != ResizeTaskState.Running) break;
        }
        task.Complete();
    }
}
