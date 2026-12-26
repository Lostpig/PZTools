using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using PZ.FFmpegTool.Common;
using PZ.FFmpegTool.Modules.Shared;
using PZ.FFmpegTool.Services;
using PZ.RxAvalonia.DataValidations;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Components;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using System.Diagnostics.CodeAnalysis;
using System.Reactive.Subjects;
using static System.Runtime.InteropServices.JavaScript.JSType;
using LD = PZ.Localization.TaskQueue;

namespace PZ.FFmpegTool.Modules.TaskQueue;

internal sealed class TaskQueuePage(TaskQueuePageModel Model) : PZPage
{
    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();
    private Border BuildOptionsPanel()
    {
        var content = PzDock().HorizontalSpacing(8)
            .LChildren(
                IconButton(MIcon.ImageAdd, () => LD.CreateTask)
                    .OnClick(_ => Model.Add())
            )
            .RChildren(
                IconButton(MIcon.Stop, () => LD.StartAll, classes: "Danger"),
                IconButton(MIcon.Play, () => LD.StopAll, classes: "Success")
            );

        return new Border()
            .Margin(0, 25).Padding(8)
            .BorderThickness(1)
            .BorderBrush(StaticColor("SemiColorBorder"))
            .CornerRadius(8)
            .Child(content);
    }

    private TabStrip BuildTabs()
    {
        return new TabStrip()
            .Theme(StaticResource<ControlTheme>("ScrollLineTabStrip"))
            .ItemsSource(() => Enum.GetValues<TabStripState>())
            .ItemTemplate<TabStripState, TabStrip>(s => PzText(TabStripStateText(s)))
            .SelectedValue(() => Model.TabState.Value)
            .OnSelectionChanged(Model.OnSelectTabState);

        static string TabStripStateText(TabStripState state) => state switch
        {
            TabStripState.All => LD.All,
            TabStripState.Completed => LD.Completed,
            TabStripState.UnCompleted => LD.UnCompleted,
            _ => throw new NotImplementedException()
        };
    }
    public static string ListCols { get; } = "1*, 120, 120, 180, 200, 200, 220";
    private DockPanel BuildTaskListPanel()
    {
        return new DockPanel()
            .Children(
                PzGrid(cols: ListCols)
                .Dock(Dock.Top)
                .Classes("ListRowHeader")
                .Children(
                    PzText(() => LD.FileName).Col(0).TextAlignment(TextAlignment.Left),
                    PzText(() => LD.Status).Col(1),
                    PzText(() => LD.Progress).Col(2),
                    PzText(() => LD.Speed).Col(3),
                    PzText(() => LD.Size).Col(4),
                    PzText(() => LD.Duration).Col(5),
                    PzText(() => LL.Base.Operation).Col(6).Align(Aligns.HCenter)
                ),
                new ScrollViewer()
                .Dock(Dock.Bottom)
                .Content(
                    new CachedList<TaskListItem, TaskContext>(Model.Ctxs)
                        .ItemCreator(() => new TaskListItem(Model))
                        .ItemFilter(TaskStatusFilter)
                )
            );
    }
    private bool TaskStatusFilter(TaskContext ctx)
    {
        if (Model.TabState.Value == TabStripState.All) return true;
        if (Model.TabState.Value == TabStripState.Completed) return ctx.IsCompleted;
        return !ctx.IsCompleted;
    }

    protected override void OnCreated()
    {
        base.OnCreated();
        Model.Initilize();
    }
    protected override Control Build()
    {
        return VStackPanel()
            .Spacing(8)
            .Children(
                BuildOptionsPanel(),
                BuildTabs(),
                BuildTaskListPanel()
            );
    }
}
internal sealed class TaskListItem(TaskQueuePageModel model) : PZComponent, IListItemComponent<TaskContext>
{
    private TaskQueuePageModel Model { get; init; } = model;
    private TaskContext? Item { get; set; }
    private Tables.FfMpegTask? Inner => Item?.Task;
    private IDisposable? ChangedDisposeble { get; set; }

    public void UpdateItem(TaskContext item)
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
        return PzGrid(cols: TaskQueuePage.ListCols)
            .Classes("ListRow")
            .Children(
                PzText(() => Inner?.FileName ?? "").Col(0),
                PzText(() => Inner?.StatusName ?? "").ClassEx(() => Inner?.Status switch
                {
                    Tables.TaskStatus.Stop => "Tertiary",
                    Tables.TaskStatus.Pending => "Secondary",
                    Tables.TaskStatus.Running => "Warning",
                    Tables.TaskStatus.Completed => "Success",
                    Tables.TaskStatus.Failed => "Danger",
                    _ => ""
                }).Col(1),
                PzText(() => $"{Item?.ProgressPercent * 100:f1}%").Col(2),
                PzText(() => $"{Item?.Speed:f2}").Col(3),
                PzText(() => $"{Item?.SizeText}").Col(4),
                PzText(() => $"{Item?.Elapsed ?? TimeSpan.Zero:hh\\:mm\\:ss}").Col(5),
                HStackPanel(Aligns.HCenter).Col(6).Spacing(10).Children(
                        IconButton(MIcon.Play, classes: "Success")
                            .ToolTip(() => LD.Start)
                            .IsVisible(() => Inner?.Status == Tables.TaskStatus.Stop)
                            .OnClick(_ => Start()),
                        IconButton(MIcon.Stop, classes: "Danger")
                            .ToolTip(() => LD.Stop)
                            .IsVisible(() => Inner?.Status == Tables.TaskStatus.Pending || Inner?.Status == Tables.TaskStatus.Running)
                            .OnClick(_ => Stop()),
                        IconButton(MIcon.FileDocumentBoxSearch)
                            .ToolTip(() => LD.ViewDetail)
                            .OnClick(_ => ViewTask()),
                        IconButton(MIcon.Delete, classes: "Danger")
                            .ToolTip(() => LL.Base.Delete)
                            .IsEnabled(() => Inner?.Status != Tables.TaskStatus.Pending && Inner?.Status != Tables.TaskStatus.Running)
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
            Model.Detail(Item);
        }
    }
    private void DeleteTask()
    {
        if (Item is not null)
        {
            Model.Delete(Item);
        }
    }
}

enum TabStripState
{
    All = 0,
    Completed = 1,
    UnCompleted = 2
}
internal sealed class TaskQueuePageModel(DialogService Dialog, DBService DB, VariantsService Variants, LogService Logger)
{
    public BehaviorSubject<TabStripState> TabState { get; } = new(TabStripState.All);
    public ReactiveList<TaskContext> Ctxs { get; } = [];
    private bool IsRunning => Ctxs.Any(t => t.IsRunning);

    private bool _inited = false;
    public void Initilize()
    {
        if (_inited)
        {
            Logger.Log("TaskQueuePageModel has repeat initilize!");
            return;
        }

        var ffts = DB.Conn.Table<Tables.FfMpegTask>().ToArray();
        Ctxs.ReplaceAll(ffts.Select(t => new TaskContext(t)));
        TabState.Subscribe(s => Ctxs.ForceNext(ChangedType.ReplaceAll, 0, Ctxs.Count));
    }
    public void OnSelectTabState(SelectionChangedEventArgs e)
    {
        if (e.Source is SelectingItemsControl c && c.SelectedValue is TabStripState s)
        {
            TabState.OnNext(s);
        }
    }

    public async void Add()
    {
        var content = new AddTaskDialog();
        var ret = await Dialog.ShowDialog(content);
        if (ret.IsSure)
        {
            ret.Value.Id = Utility.CreateGuid();
            ret.Value.UpdateTime = DateTime.Now;
            ret.Value.CreateTime = DateTime.Now;

            DB.Conn.Insert(ret.Value);
            Ctxs.Add(new TaskContext(ret.Value));
        }
    }
    public void Detail(TaskContext ctx)
    {
        var content = new TaskDetailDialog(ctx.Task);
        _ = Dialog.ShowDialog(content);
    }
    public async void Delete(TaskContext ctx)
    {
        if (!ctx.IsStopped) return;

        var ret = await Dialog.DeleteConfirm();
        if (ret.IsSure)
        {
            DB.Conn.Delete(ctx.Task);
            Ctxs.Remove(ctx);

            ctx.Dispose();
        }
    }
    public void Start(TaskContext ctx)
    {
        var ffPath = Variants.GetVariant(VariantFields.FfmpegPath);
        if (string.IsNullOrWhiteSpace(ffPath) || !File.Exists(ffPath))
        {
            Dialog.Alert(LD.MSG_FfmpegNotSetOrNotExists);
            return;
        }

        ctx.Ready();
        StartTask(ffPath);
    }
    public void Stop(TaskContext ctx)
    {
        ctx.Stop();
    }

    private TaskContext? _currentTask;
    private System.Timers.Timer? _updateTimer;
    [MemberNotNull(nameof(_updateTimer))]
    private void InitTimer()
    {
        if (_updateTimer is null)
        {
            _updateTimer = new(500);
            _updateTimer.Elapsed += TimerElapsed;
        }
    }
    private void TimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        _currentTask?.FireUpdate();
    }
    private async void StartTask(string ffPath)
    {
        if (IsRunning) return;
        InitTimer();

        while (true)
        {
            _currentTask = Ctxs.FirstOrDefault(t => t.Task.Status == Tables.TaskStatus.Pending);
            if (_currentTask is null)
            {
                _updateTimer.Stop();
                break;
            }

            if (!_updateTimer.Enabled)
            {
                _updateTimer.Start();
            }
            await _currentTask.Start(ffPath);
            SaveTask(_currentTask);
        }
    }
    private void SaveTask(TaskContext task)
    {
        task.Task.UpdateTime = DateTime.Now;
        DB.Conn.Update(task.Task);
    }
}
