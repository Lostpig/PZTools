using System.Reactive.Subjects;

namespace PZ.Tools.Services;

internal enum BroadcastEvent
{
    LanguageChanged,
    ThemeChanged,
    WindowActivated,
    DateChanged,
    RemindStateChanged,
    DailyRecorded,
    DataImported,
    TimerTick
}

internal sealed class BroadcastService
{
    private readonly Subject<BroadcastEvent> _broadcast = new();
    public IObservable<BroadcastEvent> Broadcast => _broadcast;
    public void Publish(BroadcastEvent ev) => _broadcast.OnNext(ev);

    private readonly Subject<string> _exceptionCatched = new();
    public IObservable<string> ExceptionCatched => _exceptionCatched;
    public void OnExceptionCatched(string message) => _exceptionCatched.OnNext(message);
}
