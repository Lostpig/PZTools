using System.Reactive.Linq;
using System.Reactive.Subjects;
using Ursa.Controls;

namespace PZ.Tools.Modules.Shared;

internal class ProgressDialog : DialogContentBase<bool>
{
    public override DialogButton[] Buttons() => [
            new DialogButton(LD.Cancel, DialogResult.Cancel) { Styles = ["Danger"] }
        ];
    public override bool Check(DialogResult buttonValue) => true;
    public override PzDialogResult<bool> GetResult(DialogResult buttonValue)
    {
        return new PzDialogResult<bool>(false, buttonValue);
    }

    public BehaviorSubject<TimeSpan> Duration { get; init; } = new(TimeSpan.Zero);
    public BehaviorSubject<double> Percent { get; init; } = new(0);
    public BehaviorSubject<string> Infomation { get; init; } = new("");
    public void Complete()
    {
        base.Close(DialogResult.OK);
    }

    public ProgressDialog(string? title) : base()
    {
        title = string.IsNullOrWhiteSpace(title) ? LD.Progress : title;

        Width = 480;
        Height = 100;
        Title = title;
        Icon = MIcon.ProgressAlert;
    }
    protected override Control Build()
    {
        return VStackPanel(Extensions.Aligns.HCenter)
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
