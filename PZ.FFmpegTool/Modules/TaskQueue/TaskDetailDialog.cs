using PZ.FFmpegTool.Common;
using PZ.FFmpegTool.Tables;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Dialog;
using PZ.RxAvalonia.Shared.Extension;
using Ursa.Common;
using LD = PZ.Localization.TaskQueue;

namespace PZ.FFmpegTool.Modules.TaskQueue;

internal sealed class TaskDetailDialog(FfMpegTask data) : DialogContentBase<Uc.DialogResult>
{
    private FfMpegTask FfTask { get; } = data;
    private string StatusClass => FfTask.Status switch
    {
        Tables.TaskStatus.Stop => "Tertiary",
        Tables.TaskStatus.Pending => "Secondary",
        Tables.TaskStatus.Running => "Warning",
        Tables.TaskStatus.Completed => "Success",
        Tables.TaskStatus.Failed => "Danger",
        _ => ""
    };

    protected override void OnCreated()
    {
        base.OnCreated();
        Title = LD.TaskDetail;
        Icon = MIcon.FileDocumentBoxSearch;
        Width = 640;
    }
    public override DialogButton[] Buttons()
    {
        return [
            DialogButton.Tertiary(LL.Base.Close, Uc.DialogResult.Cancel)
        ];
    }
    public override bool Check(Uc.DialogResult buttonValue) => true;
    public override DialogReturn<Uc.DialogResult> GetReturn(Uc.DialogResult buttonValue) => new(buttonValue, buttonValue);

    private static string SizeText(long size)
    {
        return size > 0 ? $"{size / 1024.0 / 1024.0:f1} MB" : "0 MB";
    }
    protected override Control Build()
    {
        double speed = FfTask.Duration.TotalSeconds > 0 ? FfTask.Duration / FfTask.Elapsed : 0;
        string command = FfmpegCommand.FormatCommand(FfTask.Command, FfTask.Input, FfTask.Output);

        return new Uc.Form() { LabelPosition = Position.Left, LabelWidth = GridLength.Star }
            .Align(Aligns.HStretch)
            .Items(
                new Uc.Divider().Content(LD.TaskInfo),
                ReadonlyBox(FfTask.Input).FormLabel(LD.Input),
                ReadonlyBox(FfTask.Output).FormLabel(LD.Output),
                ReadonlyBox(command)
                    .FormLabel(() => LD.Command)
                    .MaxHeight(160)
                    .Classes("TextArea"),
                ReadonlyBox(FfTask.CreateTime.ToString("yyyy-MM-dd HH:mm:ss")).FormLabel(LD.CreateTime),
                ReadonlyBox(FfTask.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss")).FormLabel(LD.UpdateTime),
                new Uc.Divider().Content(LD.TaskStatus),
                PzText(FfTask.StatusName, classes: StatusClass).FormLabel(LD.Status),
                PzText(FfTask.DurationText).FormLabel(LD.Duration),
                PzText(FfTask.ElapsedText).FormLabel(LD.Elapsed),
                PzText(SizeText(FfTask.InputSize)).FormLabel(LD.InputSize),
                PzText(SizeText(FfTask.OutputSize)).FormLabel(LD.OutputSize),
                PzText($"{speed:f1}X").FormLabel(LD.Speed),
                new Uc.Divider().Content(LD.TaskLog),
                ReadonlyBox(FfTask.Log)
                    .FormLabel(LD.Log)
                    .MaxHeight(160)
                    .Classes("TextArea")
            );
    }
}
