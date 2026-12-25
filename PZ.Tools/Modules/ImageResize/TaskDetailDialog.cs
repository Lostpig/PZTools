using PZ.RxAvalonia.Shared.Dialog;
using Ursa.Common;
using LD = PZ.Localization.ImageResize;

namespace PZ.Tools.Modules.ImageResize;

internal sealed class TaskDetailDialog : DialogContentBase<ResizeTask>
{
    private ResizeTask Model { get; init; }
    public TaskDetailDialog(ResizeTask model)
    {
        Model = model;

        Title = LD.Detail;
        Icon = MIcon.FileCsvOutline;
        Width = 640;
    }

    
    protected override Control Build()
    {
        return new Uc.Form() { LabelPosition = Position.Left, LabelWidth = GridLength.Star }
            .Align(Aligns.HStretch)
            .Items(
                new Uc.Divider().Content(() => LD.TaskDetail),
                PzTextBox(() => Model.ModeName)
                    .FormLabel(LD.Mode)
                    .IsReadOnly(true),
                PzTextBox(() => Model.Source)
                    .FormLabel(LD.Source)
                    .IsReadOnly(true),
                PzTextBox(() => Model.Dest)
                    .FormLabel(LD.Destination)
                    .IsReadOnly(true),
                PzTextBox(() => $"{Model.CreateTime:yyy-MM-dd HH:mm:ss}")
                    .FormLabel(LD.AddTime)
                    .IsReadOnly(true),
                new Uc.Divider().Content(() => LD.Options),
                PzTextBox(Model.Format.ToString)
                    .FormLabel(LD.Format)
                    .IsReadOnly(true),
                PzTextBox(Model.MaxSize.ToString)
                    .FormLabel(LD.MaxSize)
                    .IsReadOnly(true),
                PzTextBox(Model.Quality.ToString)
                    .FormLabel(LD.Quality)
                    .IsReadOnly(true),
                PzTextBox(Model.Lossless.ToString)
                    .FormLabel(LD.LossLess)
                    .IsReadOnly(true),
                new Uc.Divider().Content(() => LD.State),
                PzTextBox(() => Model.StateName)
                    .FormLabel(LD.State)
                    .IsReadOnly(true),
                PzTextBox(() => $"{Model.ResizedCount} / {Model.FilesCount}")
                    .FormLabel(LD.Progress)
                    .IsReadOnly(true),
                PzTextBox(() => $"{Model.Duration():hh\\:mm\\:ss}")
                    .FormLabel(LD.Duration)
                    .IsReadOnly(true),
                PzTextBox(() => $"{Model.ErrorMessage}")
                    .FormLabel(LD.ErrorMessage)
                    .Height(90)
                    .Classes("TextArea")
                    .IsReadOnly(true)
            );
    }

    public override DialogButton[] Buttons()
    {
        return [DialogButton.Tertiary(LL.Base.Close, Uc.DialogResult.Cancel)];
    }
    public override bool Check(Uc.DialogResult buttonValue)
    {
        return true;
    }
    public override DialogReturn<ResizeTask> GetReturn(Uc.DialogResult buttonValue)
    {
        return new DialogReturn<ResizeTask>(Model, buttonValue);
    }
}
