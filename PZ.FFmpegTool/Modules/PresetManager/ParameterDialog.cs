using PZ.RxAvalonia.DataValidations;
using PZ.RxAvalonia.Extensions;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Dialog;
using PZ.RxAvalonia.Shared.Extension;
using Ursa.Common;
using LD = PZ.Localization.PresetManager;

namespace PZ.FFmpegTool.Modules.PresetManager;

internal class ParameterDialog : DialogContentBase<Tables.PresetParameter>
{
    private readonly bool _isEdit;
    private Tables.PresetParameter Model { get; }
    public ParameterDialog()
    {
        _isEdit = false;
        Model = new();
    }
    public ParameterDialog(Tables.PresetParameter model)
    {
        _isEdit = true;
        Model = new()
        {
            Order = model.Order,
            Label = model.Label,
            Color = model.Color,
            Command = model.Command
        };
    }

    protected override void OnCreated()
    {
        Icon = MIcon.ApplicationBraces;
        Width = 480;
        // Height = 400;
        Title = $"{(_isEdit ? LD.Edit : LD.Add)}{LD.Parameter}";
        RegisterDataValidation();
    }

    public override DialogButton[] Buttons()
    {
        return [
            DialogButton.Primary(_isEdit ? LL.Base.Save : LD.Add, Uc.DialogResult.OK).SetValidation(true),
            DialogButton.Tertiary(LL.Base.Cancel, Uc.DialogResult.Cancel)
        ];
    }
    public override bool Check(Uc.DialogResult buttonValue)
    {
        return CheckDataValidation();
    }
    public override DialogReturn<Tables.PresetParameter> GetReturn(Uc.DialogResult buttonValue)
    {
        return new(Model, buttonValue);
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
                    PzNumericInt(() => Model.Order)
                        .OnValueChanged(n => Model.Order = n ?? 0)
                        .FormLabel(() => LD.Order)
                        .DataValidation(DataValidations.MinValue(0))
                        .DataValidation(DataValidations.MaxValue(99999)),
                    PzTextBox(() => Model.Label).FormLabel(() => LD.Label)
                        .OnTextChanged(e => Model.Label = e.Text())
                        .FormRequired(true)
                        .Validation(DataValidations.Required())
                        .Validation(DataValidations.MaxLength(20)),
                    PzTextBox(() => Model.Command).FormLabel(() => LD.Command)
                        .OnTextChanged(e => Model.Command = e.Text())
                        .MaxHeight(160)
                        .Classes("TextArea")
                        .Validation(DataValidations.Required())
                        .Validation(DataValidations.MaxLength(200))
                )
            );
    }
}
