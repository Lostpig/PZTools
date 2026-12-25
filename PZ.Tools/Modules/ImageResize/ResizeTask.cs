using System.Reactive.Subjects;
using LD = PZ.Localization.ImageResize;

namespace PZ.Tools.Modules.ImageResize;

enum ResizeTaskMode
{
    SingleFile,
    Directory
}
enum ResizeTaskState
{
    Stop,
    Waiting,
    Running,
    Complete,
    Error
}
internal sealed class ResizeTask(ResizeTaskMode mode, string source, string dest, ImageResizerFormat format, int quality, int maxSize, bool lossless)
{
    public static string StateText(ResizeTaskState state)
    {
        return state switch
        {
            ResizeTaskState.Stop => LD.Stop,
            ResizeTaskState.Waiting => LD.Waiting,
            ResizeTaskState.Running => LD.Running,
            ResizeTaskState.Complete => LD.Complete,
            ResizeTaskState.Error => LD.Error,
            _ => "Unknown",
        };
    }
    public static string ModeText(ResizeTaskMode mode)
    {
        return mode switch
        {
            ResizeTaskMode.Directory => LD.Directory,
            ResizeTaskMode.SingleFile => LD.SingleFile,
            _ => "Unknown",
        };
    }

    private Subject<System.Reactive.Unit> Changer { get; } = new();
    public IObservable<System.Reactive.Unit> Changed => Changer;

    public ResizeTaskMode Mode { get; init; } = mode;
    public string ModeName => ModeText(Mode);
    public string Source { get; init; } = source;
    public string Dest { get; init; } = Path.ChangeExtension(dest, ImageResizer.GetExtention(format));
    public ResizeTaskState State { get; private set; } = ResizeTaskState.Stop;
    public string StateName => StateText(State);

    public ImageResizerFormat Format { get; init; } = format;
    public int Quality { get; init; } = quality;
    public int MaxSize { get; init; } = maxSize;
    public bool Lossless { get; init; } = lossless;

    public DateTime CreateTime { get; init; } = DateTime.Now;
    DateTime StartTime;
    DateTime EndTime;

    public int FilesCount { get; private set; }
    public int ResizedCount { get; private set; } = 0;
    public double Percent => FilesCount > 0 ? ResizedCount * 100.0 / FilesCount : 0;

    public string ErrorMessage { get; private set; } = "";
    private Action? CancelAction;

    public void Ready()
    {
        if (State == ResizeTaskState.Stop) State = ResizeTaskState.Waiting;
        Update();
    }
    public void Start(int filesCount, Action? cta)
    {
        State = ResizeTaskState.Running;
        StartTime = DateTime.Now;
        FilesCount = filesCount;
        CancelAction = cta;
        Update();
    }
    public void Progress(int count)
    {
        if (State == ResizeTaskState.Running) ResizedCount = count;
    }
    public void Complete()
    {
        ResizedCount = FilesCount;
        State = ResizeTaskState.Complete;
        EndTime = DateTime.Now;
        CancelAction = null;
        Update();
    }
    public void Cancel()
    {
        // SingleFile 不支持取消
        if (State == ResizeTaskState.Running && Mode == ResizeTaskMode.Directory)
        {
            State = ResizeTaskState.Stop;
            CancelAction?.Invoke();
            CancelAction = null;
        }
        else if (State == ResizeTaskState.Waiting)
        {
            State = ResizeTaskState.Stop;
        }
        Update();
    }
    public void Error(string errorMessage)
    {
        State = ResizeTaskState.Error;
        ErrorMessage = errorMessage;
        CancelAction = null;
        Update();
    }
    public void Update() 
    {
        Changer.OnNext(System.Reactive.Unit.Default);
    }

    public TimeSpan Duration()
    {
        if (State == ResizeTaskState.Running) return DateTime.Now - StartTime;
        if (State == ResizeTaskState.Complete) return EndTime - StartTime;
        return TimeSpan.Zero;
    }
}

