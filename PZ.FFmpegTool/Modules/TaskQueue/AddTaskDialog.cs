using Avalonia.Platform.Storage;
using Microsoft.Extensions.DependencyInjection;
using PZ.FFmpegTool.Common;
using PZ.FFmpegTool.Services;
using PZ.RxAvalonia.DataValidations;
using PZ.RxAvalonia.Extensions;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Dialog;
using PZ.RxAvalonia.Shared.Extension;
using System.Text.Json;
using Ursa.Common;
using LD = PZ.Localization.TaskQueue;

namespace PZ.FFmpegTool.Modules.TaskQueue;

internal sealed class AddTaskDialog : DialogContentBase<Tables.FfMpegTask>
{
    private Tables.FfMpegTask Data { get; } = new();
    private List<Tables.Preset> Presets { get; }
    private Tables.Preset? SelectedPreset { 
        get; 
        set
        {
            field = value;
            UpdateState();
        }
    }
    private string PracticalCommand { get; set; } = "";

    public AddTaskDialog()
    {
        var db = ApplicationContext.Current.GetInstance<IServiceProvider>().GetRequiredService<DBService>();
        Presets = db.Conn.Table<Tables.Preset>().ToList();
        SelectedPreset = Presets.FirstOrDefault();
    }

    protected override void OnCreated()
    {
        Width = 560;
        Icon = MIcon.ImageAdd;
        Title = LD.CreateTask;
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
                    new DockPanel().FormLabel(() => LD.Input).FormRequired(true)
                        .HorizontalSpacing(8)
                        .Children(
                            PzButton(() => LD.Choose)
                                .Align(Aligns.Top)
                                .Dock(Dock.Right)
                                .OnClick(_ => ChooseInput()),
                            PzTextBox(() => Data.Input)
                                .Dock(Dock.Left)
                                .IsReadOnly(true)
                                .Validation(DataValidations.Required())
                                .Validation(new FileExistsValidtion())
                        ),
                    new DockPanel().FormLabel(() => LD.Output).FormRequired(true)
                        .HorizontalSpacing(8)
                        .Children(
                            PzButton(() => LD.Choose)
                                .Align(Aligns.Top)
                                .Dock(Dock.Right)
                                .OnClick(_ => ChooseOutput()),
                            PzTextBox(() => Data.Output)
                                .Dock(Dock.Left)
                                .IsReadOnly(true)
                                .Validation(DataValidations.Required())
                        ),
                    HStackPanel().FormLabel(() => LD.Preset)
                        .Spacing(8)
                        .Children(
                            new ComboBox()
                                .Width(200)
                                .Align(Aligns.HStretch)
                                .ItemsSource(Presets)
                                .ItemTemplate<Tables.Preset, ComboBox>(d => PzText(d?.Name ?? ""))
                                .SelectedValue(() => SelectedPreset)
                                .OnSelectionChanged(e => SelectedPreset = e.ValueObj<Tables.Preset>()),
                            PzButton(() => LD.Load)
                                .IsEnabled(() => SelectedPreset is not null)
                                .OnClick(_ => LoadPreset())
                        ),
                    PzTextBox(() => Data.Command).FormLabel(() => LD.Command)
                        .OnTextChanged(CommandChanged)
                        .MaxHeight(160)
                        .Classes("TextArea")
                        .Validation(DataValidations.Required())
                        .Validation(DataValidations.MaxLength(500)),
                    PzTextBox(() => PracticalCommand).FormLabel(() => LD.PracticalCommand)
                        .IsReadOnly(true)
                        .MaxHeight(160)
                        .Classes("TextArea")
                )
            );
    }
    private void LoadPreset()
    {
        if (SelectedPreset is not null)
        {
            Data.Command = SelectedPreset.LoadCommand();
            UpdateState();
        }
    }
    private void CommandChanged(TextChangedEventArgs e)
    {
        Data.Command = e.Text();
        UpdatePracticalCommand();
    }
    private void UpdatePracticalCommand()
    {
        PracticalCommand = FfmpegCommand.FormatCommand(Data.Command, Data.Input, Data.Output);
        UpdateState();
    }
    private async void ChooseInput()
    {
        var mw = ApplicationContext.Current.GetInstance<MainWindow>();
        var result = await mw.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = LD.Input,
            FileTypeFilter = [new($"video files") { Patterns = Utility.VideoExts }],
            AllowMultiple = false,
        });

        if (result.Count >= 1)
        {
            Data.Input = result[0].Path.LocalPath;
            UpdatePracticalCommand();
        }
    }
    private async void ChooseOutput()
    {
        string outputName = "output.mp4";
        if (!string.IsNullOrWhiteSpace(Data.Input))
        {
            var f = Path.GetFileNameWithoutExtension(Data.Input);
            if (!string.IsNullOrWhiteSpace(f))
            {
                outputName = f + "_output.mp4";
            }
        }

        var mw = ApplicationContext.Current.GetInstance<MainWindow>();
        var result = await mw.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = LD.Output,
            SuggestedFileName = outputName,
            DefaultExtension = ".mp4",
        });

        if (result is not null)
        {
            Data.Output = result.Path.LocalPath;
            UpdatePracticalCommand();
        }
    }

    public override DialogButton[] Buttons()
    {
        return [
            DialogButton.Primary(LL.Base.Add, Uc.DialogResult.OK).SetValidation(true),
            DialogButton.Tertiary(LL.Base.Cancel, Uc.DialogResult.Cancel)
        ];
    }
    public override bool Check(Uc.DialogResult buttonValue)
    {
        return CheckDataValidation();
    }
    public override DialogReturn<Tables.FfMpegTask> GetReturn(Uc.DialogResult buttonValue)
    {
        return new(Data, buttonValue);
    }
}
