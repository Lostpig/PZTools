using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using PZ.FFmpegTool.Common;
using PZ.FFmpegTool.Modules.Shared;
using PZ.FFmpegTool.Services;
using PZ.FFmpegTool.Tables;
using PZ.RxAvalonia.DataValidations;
using PZ.RxAvalonia.Extensions;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using System.Reactive;
using System.Reactive.Subjects;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Ursa.Common;
using LD = PZ.Localization.PresetManager;

namespace PZ.FFmpegTool.Modules.PresetManager;

internal class UpdateTextBlock : Decorator, IDeclarativeComponent
{
    private readonly Func<string> _getter;
    private readonly TextBlock _text;
    public UpdateTextBlock(Func<string> getter)
    {
        _getter = getter;
        _text = new()
        {
            Text = getter()
        };

        Child = _text;
    }

    public void UpdateState()
    {
        _text.Text = _getter();
    }
}
internal sealed class PresetManagerPage(PresetManagerPageModel Model) : PZPage
{
    private PresetItemModel? Current => Model.Current;
    private readonly ComboBox PresetBox = new(); 

    private UpdateTextBlock CreateText(Func<string> getter)
    {
        var t = new UpdateTextBlock(getter);
        AddDependentView(t);
        t.Unloaded += OnUnloaded;
        return t;

        void OnUnloaded(object? sender, RoutedEventArgs e)
        {
            RemoveDependentView(t);
            t.Unloaded -= OnUnloaded;
        }
    }
    private DockPanel BuildHeader()
    {
        PresetBox.Width(300)
            .ItemsSourceEx(Model.Presets)
            .ItemTemplate<PresetItemModel, ComboBox>(p => CreateText(() => p?.Name ?? ""))
            .SelectedValue(() => Model.Current)
            .OnSelectionChanged(Model.PresetChanged);

        return PzDock().HorizontalSpacing(8)
            .LChildren(
                PzText(() => LD.Preset).Align(Aligns.VCenter),
                PresetBox,
                IconButton(MIcon.Add, () => LD.Create).OnClick(_ => Model.Create()),
                IconButton(MIcon.Remove, () => LD.Delete, classes: "Danger").OnClick(_ => Model.Delete())
            )
            .RChildren(
                IconButton(MIcon.FileExport, () => LD.Export, classes: "Warning").OnClick(_ => Model.Export()),
                IconButton(MIcon.FileImport, () => LD.Import, classes: "Success").OnClick(_ => Model.Import())
            );
    }
    private Border BuildInfoPanel()
    {
        var content = new Uc.Form() { LabelPosition = Position.Left, LabelWidth = GridLength.Star }
            .Align(Aligns.HStretch)
            .Items(
                PzTextBox(() => Current?.Name ?? "")
                    .OnTextChanged(e => Current?.Name = e.Text())
                    .FormLabel(() => LD.Name)
                    .FormRequired(true)
                    .Validation(DataValidations.Required())
                    .Validation(DataValidations.MaxLength(30)),
                PzTextBox(() => Current?.Remark ?? "")
                    .OnTextChanged(e => Current?.Remark = e.Text())
                    .FormLabel(() => LD.Remark)
                    .MaxHeight(200)
                    .Classes("TextArea")
                    .Validation(DataValidations.MaxLength(500)),
                PzText(() => Current?.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss") ?? "")
                    .FormLabel(() => LD.UpdateTime),
                IconButton(MIcon.ContentSave, () => LL.Base.Save, classes: "Success")
                    .OnClick(_ => Model.SaveCurrent()),
                new Uc.Divider().Content(() => LD.CommandPreview),
                PzTextBox(Model.PreviewCommand)
                    .FormLabel(() => LD.Command)
                    .IsReadOnly(true)
                    .MaxHeight(240)
                    .Classes("TextArea")
            );

        return PzBorder()
            .Padding(8)
            .BorderThickness(1)
            .BorderBrush(StaticColor("SemiColorBorder"))
            .CornerRadius(8)
            .Child(content);
    }

    private readonly string ParamListCol = "120, 150, *, 200";
    private Border BuildParametersPanel()
    {
        var content = PzGrid(rows: "auto, auto, *")
            .RowSpacing(8)
            .Children(
                HStackPanel().Row(0).Children(
                    IconButton(MIcon.Add, () => LD.Add).OnClick(_ => Model.AddParameter())
                ),
                PzGrid(cols: ParamListCol).Row(1)
                .Classes("ListRowHeader")
                .Children(
                    PzText(() => LD.Order).Col(0).TextAlignment(TextAlignment.Left),
                    PzText(() => LD.Label).Col(1).TextAlignment(TextAlignment.Left),
                    PzText(() => LD.Command).Col(2),
                    PzText(() => LL.Base.Operation).Col(3).Align(Aligns.HCenter)
                ),
                new ScrollViewer().Row(2)
                .Content(
                    new ItemsControl()
                    .ItemsPanel(VStackPanel(Aligns.HStretch).Spacing(8))
                    .ItemsSourceEx(Model.CurrentList)
                    .ItemTemplate<PresetParameter, ItemsControl>(ParameterItemTemplate)
                )
            );

        return PzBorder()
            .Padding(16)
            .BorderThickness(1)
            .BorderBrush(StaticColor("SemiColorBorder"))
            .CornerRadius(8)
            .Child(content);
    }
    private Grid ParameterItemTemplate(PresetParameter item)
    {
        return PzGrid(cols: ParamListCol)
            .Classes("ListRow")
            .Children(
                PzText(item.Order.ToString()).Col(0),
                PzText(item.Label).Col(1),
                PzText(item.Command).TextTrimming(TextTrimming.CharacterEllipsis).Col(2),
                HStackPanel(Aligns.HCenter).Col(3).Spacing(10).Children(
                    IconButton(MIcon.Edit).OnClick(_ => Model.EditParameter(item)),
                    IconButton(MIcon.Delete, classes: "Danger").OnClick(_ => Model.DeleteParameter(item))
                )
            );
    }

    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();
    protected override Control Build()
    {
        return PzGrid(rows: "auto, *", cols: "400, *")
            .RowSpacing(16)
            .ColumnSpacing(16)
            .Children(
                BuildHeader().Cell(0, 0).ColSpan(2),
                BuildInfoPanel().Cell(0, 1).IsVisible(() => Current is not null),
                BuildParametersPanel().Cell(1, 1).IsVisible(() => Current is not null)
            );
    }
    protected override IEnumerable<IDisposable> WhenActivate()
    {
        return [
            Model.Updater.Subscribe(_ => UpdateState())
        ];
    }
}

internal class PresetItemModel
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(GuidConverter))]
    public Guid Id { get; set; } = Guid.Empty;
    [JsonPropertyName("n")]
    public string Name { get; set; } = "";
    [JsonPropertyName("r")]
    public string Remark { get; set; } = "";
    [JsonPropertyName("t")]
    public DateTime UpdateTime { get; set; } = DateTime.MinValue;
    [JsonPropertyName("p")]
    public List<PresetParameter> Parameters { get; set; } = [];

    public void ReplaceParameter(PresetParameter old, PresetParameter newer)
    {
        var i = Parameters.IndexOf(old);
        if (i < 0)
        {
            throw new ArgumentException("old parameter not in this preset!");
        }

        Parameters[i] = newer;
    }
    public Tables.Preset ToPreset()
    {
        var paramJson = JsonSerializer.Serialize(Parameters);
        return new Tables.Preset()
        {
            Id = Id,
            Name = Name,
            Remark = Remark,
            UpdateTime = UpdateTime,
            Parameters = paramJson
        };
    }

    private PresetItemModel()
    {

    }
    
    public static PresetItemModel Load(Tables.Preset preset)
    {
        var model = new PresetItemModel
        {
            Id = preset.Id,
            Name = preset.Name,
            Remark = preset.Remark,
            UpdateTime = preset.UpdateTime,
            Parameters = [.. preset.LoadParameters()]
        };

        return model;
    }
    public static PresetItemModel Create()
    {
        int i = 1;
        return new PresetItemModel()
        {
            Id = Utility.CreateGuid(),
            Name = LD.NewPreset,
            Remark = "",
            UpdateTime = DateTime.Now,
            Parameters = [
                    new(i++, LD.Banner, "-hide_banner"),
                    new(i++, LD.Overwrite, "-y"),
                    new(i++, LD.Decoder, "-hwaccel auto"),
                    new(i++, LD.Input, "-i {input} -map 0:v:0? -map 0:a:0?"),
                    new(i++, LD.VideoCoder, "-c:v:0 libx264 -preset:v:0 slower -global_quality:v:0 24"),
                    new(i++, LD.AudioCoder, "-c:a:0 aac"),
                    new(i++, LD.Output, "{output}")
                ]
        };
    }
}

internal sealed class PresetManagerPageModel : PZPageModel
{
    public PresetManagerPageModel(DialogService dialog, DBService db, NotificationService notification, ExceptionService exService)
    {
        Dialog = dialog;
        DB = db;
        Notification = notification;
        ExService = exService;

        CurrentList.Subscribe(_ =>
        {
            var s = CurrentList.Select(i => i.Command);
            PreviewCommand.OnNext(string.Join(' ', s));
        });

        LoadPresets();
    }
    private DialogService Dialog { get; }
    private DBService DB { get; }
    private NotificationService Notification { get; }
    private ExceptionService ExService { get; }

    private readonly Subject<Unit> _updater = new();
    public IObservable<Unit> Updater => _updater;
    private void UpdateState()
    {
        _updater.OnNext(default);
    }

    public ReactiveList<PresetItemModel> Presets { get; } = [];
    public PresetItemModel? Current { get; private set; } = null;
    public ReactiveList<PresetParameter> CurrentList { get; } = [];
    public BehaviorSubject<string?> PreviewCommand { get; private set; } = new("");

    public void Create()
    {
        var newItem = PresetItemModel.Create();
        Presets.Add(newItem);
        SetCurrent(newItem);
    }
    public void Delete()
    {
        if (Current is not null)
        {
            DB.Conn.Delete<Tables.Preset>(Current.Id);
            Presets.Remove(Current);

            if (Presets.Count > 0)
            {
                SetCurrent(Presets[0]);
            }
            else
            {
                SetCurrent(null);
            }
        }
    }

    private void LoadPresets()
    {
        var presets = DB.Conn.Table<Tables.Preset>().Select(p => PresetItemModel.Load(p));
        Presets.ReplaceAll(presets);
        if (Presets.Count > 0)
        {
            SetCurrent(Presets[0]);
        }
        else
        {
            SetCurrent(null);
        }
    }
    public void PresetChanged(SelectionChangedEventArgs e)
    {
        // e.Handled = true;
        var value = e.ValueObj<PresetItemModel>();
        if (value is not null)
        {
            SetCurrent(value);
        }
    }
    private void SetCurrent(PresetItemModel? value)
    {
        if (value == Current) return;

        Current = value;

        CurrentList.ReplaceAll(value?.Parameters ?? []);
        CurrentList.Sort((a, b) => a.Order - b.Order);

        UpdateState();
    }
    public void SaveCurrent()
    {
        if (Current is not null)
        {
            Current.UpdateTime = DateTime.Now;
            var p = Current.ToPreset();
            DB.Conn.InsertOrReplace(p);

            UpdateState();
        }
    }

    public async void AddParameter()
    {
        var ret = await Dialog.ShowDialog(new ParameterDialog());
        if (ret.IsSure)
        {
            Current?.Parameters.Add(ret.Value);
            CurrentList.Add(ret.Value);
            CurrentList.Sort((a, b) => a.Order - b.Order);
        }
    }
    public async void EditParameter(PresetParameter item)
    {
        var ret = await Dialog.ShowDialog(new ParameterDialog(item));
        if (ret.IsSure)
        {
            Current?.ReplaceParameter(item, ret.Value);
            CurrentList.Replace(item, ret.Value);
            CurrentList.Sort((a, b) => a.Order - b.Order);
        }
    }
    public async void DeleteParameter(PresetParameter item)
    {
        var ret = await Dialog.DeleteConfirm();
        if (ret.IsSure)
        {
            Current?.Parameters.Remove(item);
            CurrentList.Remove(item);
        }
    }

    public async void Export()
    {
        var file = await WindowStorage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = LD.Export,
            SuggestedFileName = $"pzff.presets-{DateTime.Now:yyyyMMddHHmmss}.json",
            DefaultExtension = "json",
        });

        if (file is not null)
        {
            try
            {
                JsonObject jsonObject = [];
                jsonObject.Add("version", DBService.DBVersion);
                jsonObject.Add("signature", Utility.ToSha256("PZFF.PRESET"));

                var presets = JsonSerializer.SerializeToNode(Presets.ToArray());
                jsonObject.Add("presets", presets);

                var jsonText = jsonObject.ToJsonString(new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                File.WriteAllText(file.Path.LocalPath, jsonText);
                Notification.Success(LD.MSG_ExportSuccess);
            }
            catch (Exception ex)
            {
                ExService.CatchException(ex);
            }
        }
    }
    public async void Import()
    {
        var result = await WindowStorage.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = LD.Import,
            FileTypeFilter = [new($"json file") { Patterns = ["*.json"] }],
            AllowMultiple = false,
        });

        if (result.Count >= 1)
        {
            try
            {
                var path = result[0].Path.LocalPath;
                string jsonStr = File.ReadAllText(path);
                JsonNode root = JsonNode.Parse(jsonStr) ?? throw new NotSupportedException("Import file is not a json file");

                int version = root["version"]?.GetValue<int>() ?? -1;
                string sign = root["signature"]?.GetValue<string>() ?? "";
                if (version != DBService.DBVersion || sign != Utility.ToSha256("PZFF.PRESET"))
                {
                    throw new NotSupportedException("Not support json file to import");
                }

                var node = root["presets"];
                var presets = node.Deserialize<PresetItemModel[]>();
                if (presets != null && presets.Length > 0)
                {
                    DB.Conn.RunInTransaction(() =>
                    {
                        foreach(var p in presets)
                        {
                            var ps = p.ToPreset();
                            ps.Id = Utility.CreateGuid();
                            DB.Conn.Insert(ps);
                        }
                    });

                    LoadPresets();
                }

                Notification.Success(LD.MSG_ImportSuccess);
            }
            catch (Exception ex)
            {
                ExService.CatchException(ex);
            }
        }
    }
}
