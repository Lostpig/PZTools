using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Dialog;
using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace PZ.FFmpegTool.Modules.Shared;

internal class ProgressDialog : DialogContentBase<bool>
{
    public override DialogButton[] Buttons() => [
            new DialogButton(LL.Base.Cancel, Uc.DialogResult.Cancel) { Styles = ["Danger"] }
        ];
    public override bool Check(Uc.DialogResult buttonValue) => true;
    public override DialogReturn<bool> GetReturn(Uc.DialogResult buttonValue)
    {
        return new DialogReturn<bool>(false, buttonValue);
    }

    public BehaviorSubject<TimeSpan> Duration { get; init; } = new(TimeSpan.Zero);
    public BehaviorSubject<double> Percent { get; init; } = new(0);
    public BehaviorSubject<string> Infomation { get; init; } = new("");
    public void Complete()
    {
        base.Close(Uc.DialogResult.OK);
    }

    public ProgressDialog(string? title) : base()
    {
        title = string.IsNullOrWhiteSpace(title) ? LL.Base.Progress : title;

        Width = 480;
        Height = 100;
        Title = title;
        Icon = MIcon.ProgressAlert;
    }
    protected override Control Build()
    {
        return VStackPanel(Aligns.HCenter)
            .Spacing(16)
            .Children(
                PzText(Duration.Select(t => $"{t:hh\\:mm\\:ss}")),
                new ProgressBar()
                    .Height(16).Width(440)
                    .Minimum(0).Maximum(100)
                    .Value(Percent),
                PzText(Infomation)
            );
    }
}
