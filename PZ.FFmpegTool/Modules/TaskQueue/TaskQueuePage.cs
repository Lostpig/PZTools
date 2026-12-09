using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using PZ.FFmpegTool.Modules.Shared;
using PZ.FFmpegTool.Services;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Components;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using System.Reactive.Subjects;
using LD = PZ.Localization.TaskQueue;

namespace PZ.FFmpegTool.Modules.TaskQueue;

internal sealed class TaskQueuePage(TaskQueuePageModel Model) : PZPage
{
    private Border BuildOptionsPanel()
    {
        var content = new DockPanel()
            .LastChildFill(false)
            .HorizontalSpacing(8)
            .Children(
                IconButton(MIcon.Create, () => LD.CreateTask).Dock(Dock.Left),
                IconButton(MIcon.Stop, () => LD.StartAll, classes: "Danger").Dock(Dock.Right),
                IconButton(MIcon.Play, () => LD.StopAll, classes: "Success").Dock(Dock.Right)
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
                )
            );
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
        var inner = Item?.Task;
        return PzGrid(cols: TaskQueuePage.ListCols)
            .Classes("ListRow")
            .Children(
                PzText(() => inner?.FileName ?? "").Col(0),
                PzText(() => inner?.StatusName ?? "").ClassEx(() => inner?.Status switch
                {
                    Tables.TaskStatus.Stop => "Tertiary",
                    Tables.TaskStatus.Pending => "Secondary",
                    Tables.TaskStatus.Running => "Warning",
                    Tables.TaskStatus.Completed => "Success",
                    Tables.TaskStatus.Failed => "Danger",
                    _ => ""
                }).Col(1),
                PzText(() => $"{Item?.ProgressPercent:f1}%").Col(2),
                PzText(() => $"{Item?.Speed:f2}").Col(3),
                PzText(() => $"{Item?.SizeText}").Col(4),
                PzText(() => $"{Item?.Progress?.Elapsed ?? TimeSpan.Zero:hh\\:mm\\:ss}").Col(5),
                HStackPanel(Aligns.HCenter).Col(6).Spacing(10).Children(
                        IconButton(MIcon.Play, classes: "Success")
                            .IsVisible(() => inner?.Status == Tables.TaskStatus.Stop)
                            .OnClick(_ => Start()),
                        IconButton(MIcon.Stop, classes: "Danger")
                            .IsVisible(() => inner?.Status == Tables.TaskStatus.Pending || inner?.Status == Tables.TaskStatus.Running)
                            .OnClick(_ => Stop()),
                        IconButton(MIcon.Details).OnClick(_ => ViewTask()),
                        IconButton(MIcon.Delete, classes: "Danger")
                            .IsEnabled(() => inner?.Status != Tables.TaskStatus.Pending && inner?.Status != Tables.TaskStatus.Running)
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
            // Model.ViewTask(Item);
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
internal sealed class TaskQueuePageModel(DialogService Dialog, DBService DB)
{
    public BehaviorSubject<TabStripState> TabState { get; } = new(TabStripState.All);
    public ReactiveList<TaskContext> Ctxs { get; } = new();
    private bool IsRunning => Ctxs.Any(t => t.IsRunning);

    public void OnSelectTabState(SelectionChangedEventArgs e)
    {
        if (e.Source is SelectingItemsControl c && c.SelectedValue is TabStripState s)
        {
            TabState.OnNext(s);
        }
    }

    public void Add()
    {

    }
    public void Edit()
    {

    }
    public async void Delete(TaskContext ctx)
    {
        if (!ctx.IsStopped) return;

        var ret = await Dialog.DeleteConfirm();
        if (ret.IsSure)
        {
            DB.Conn.Delete(ctx.Task);
            Ctxs.Remove(ctx);
        }
    }
    public void Start(TaskContext ctx)
    {
        ctx.Ready();
        StartTask();
    }
    public void Stop(TaskContext ctx)
    {
        ctx.Stop();
    }

    private async void StartTask()
    {
        if (IsRunning) return;

        var task = Ctxs.FirstOrDefault(t => t.Task.Status == Tables.TaskStatus.Pending);
        if (task is null)
        {
            return;
        }

        await task.Start();
        StartTask();
    }
}
