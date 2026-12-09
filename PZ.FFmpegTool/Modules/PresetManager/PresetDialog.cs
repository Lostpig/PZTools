using PZ.FFmpegTool.Common;
using PZ.RxAvalonia.DataValidations;
using PZ.RxAvalonia.Extensions;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Dialog;
using PZ.RxAvalonia.Shared.Extension;
using Ursa.Common;
using LD = PZ.Localization.PresetManager;

namespace PZ.FFmpegTool.Modules.PresetManager;

internal sealed class PresetDialog : DialogContentBase<Tables.Preset>
{
    private readonly bool _isEdit;
    private Tables.Preset Data { get; }

    public PresetDialog()
    {
        _isEdit = false;
        Data = new()
        {
            Id = Utility.CreateUUID(),
        };
    }
    public PresetDialog(Tables.Preset preset)
    {
        _isEdit = true;
        Data = new()
        {
            Id = preset.Id,
            Label = preset.Label,
            Remark = preset.Remark,
            Command = preset.Command,
            UpdateTime = preset.UpdateTime
        };
    }

    protected override void OnCreated()
    {
        Width = 480;
        // Height = 400;
        Title = LD.Preset;
        RegisterDataValidation();
    }
    protected override Control Build()
    {
        return VStackPanel()
            .Align(Aligns.HStretch)
            .Spacing(10)
            .Children(
                new Uc.Form() { LabelPosition = Position.Left, LabelWidth = GridLength.Star }
                .Align(Aligns.HStretch)
                .Items(
                    PzTextBox(() => Data.Label).FormLabel(() => LD.Label)
                        .OnTextChanged(e => Data.Label = e.Text())
                        .FormRequired(true)
                        .Validation(DataValidations.Required())
                        .Validation(DataValidations.MaxLength(50)),
                    PzTextBox(() => Data.Remark).FormLabel(() => LD.Remark)
                        .OnTextChanged(e => Data.Remark = e.Text())
                        .MaxHeight(16)
                        .Classes("TextArea")
                        .Validation(DataValidations.MaxLength(500)),
                    PzTextBox(() => Data.Command).FormLabel(() => LD.Command)
                        .OnTextChanged(e => Data.Command = e.Text())
                        .MaxHeight(160)
                        .Classes("TextArea")
                        .Validation(DataValidations.Required())
                        .Validation(DataValidations.MaxLength(500))
                )
            );
    }

    public override DialogButton[] Buttons()
    {
        return [
            DialogButton.Primary(_isEdit ? LL.Base.Save :LL.Base.Add, Uc.DialogResult.OK).SetValidation(true),
            DialogButton.Tertiary(LL.Base.Cancel, Uc.DialogResult.Cancel)
        ];
    }
    public override bool Check(Uc.DialogResult buttonValue)
    {
        return CheckDataValidation();
    }
    public override DialogReturn<Tables.Preset> GetReturn(Uc.DialogResult buttonValue)
    {
        return new(Data, buttonValue);
    }
}
