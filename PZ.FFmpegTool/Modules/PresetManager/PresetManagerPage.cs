using Avalonia.Controls.Primitives;
using Avalonia.Media;
using PZ.FFmpegTool.Modules.Shared;
using PZ.FFmpegTool.Services;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Service;
using System.Reactive.Linq;
using LD = PZ.Localization.PresetManager;

namespace PZ.FFmpegTool.Modules.PresetManager;


internal sealed class PresetManagerPage(PresetManagerPageModel Model) : PZPage
{
    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();
    private Border BuildHeader()
    {
        return PzBorder(bottom: 1)
            .Padding(16)
            .Child(
                HStackPanel()
                .Spacing(8)
                .Children(
                    IconButton(MIcon.Add, () => LD.Add).OnClick(_ => Model.Add())
                )
            );
    }
    private static readonly string ParamListCol = "150, 220, *, 200";
    private Grid BuildList()
    {
        return PzGrid(rows: "auto, *")
            .Children(
                PzGrid(cols: ParamListCol).Row(0)
                .Classes("ListRowHeader")
                .Children(
                    PzText(() => LD.Label).Col(0).TextAlignment(TextAlignment.Left),
                    PzText(() => LD.UpdateTime).Col(1),
                    PzText(() => LD.Command).Col(2),
                    PzText(() => LL.Base.Operation).Col(3).Align(Aligns.HCenter)
                ),
                new ScrollViewer().Row(1)
                .Content(
                    new ItemsControl()
                    .ItemsPanel(VStackPanel(Aligns.HStretch).Spacing(5))
                    .ItemsSourceEx(Model.Presets)
                    .ItemTemplate<Tables.Preset, ItemsControl>(ItemTemplate)
                )
            );

    }
    private Grid ItemTemplate(Tables.Preset item)
    {
        return PzGrid(cols: ParamListCol)
            .Classes("ListRow")
            .Children(
                PzText(item.Label).Col(0),
                PzText($"{item.UpdateTime:yyyy-MM-dd HH:mm:ss}").Col(1),
                PzText(item.Command).TextTrimming(TextTrimming.CharacterEllipsis).Col(2),
                HStackPanel(Aligns.HCenter).Col(3).Spacing(10).Children(
                    IconButton(MIcon.Edit).OnClick(_ => Model.Edit(item)),
                    IconButton(MIcon.Delete, classes: "Danger").OnClick(_ => Model.Delete(item))
                )
            );
    }

    protected override void OnCreated()
    {
        base.OnCreated();
        Model.Update();
    }
    protected override Control Build()
    {
        return PzGrid(rows: "auto, *")
            .RowSpacing(8)
            .Children(
                BuildHeader().Row(0),
                BuildList().Row(1)
            );
    }
}

internal sealed class PresetManagerPageModel(DialogService dialog, DBService db) : PZPageModel
{
    public ReactiveList<Tables.Preset> Presets { get; init; } = [];

    public void Update()
    {
        var presets = db.Conn.Table<Tables.Preset>().OrderByDescending(p => p.UpdateTime).ToList();
        Presets.ReplaceAll(presets);
    }

    public async void Add()
    {
        var content = new PresetDialog();
        var ret = await dialog.ShowDialog(content);
        if (ret.IsSure)
        {
            ret.Value.UpdateTime = DateTime.Now;
            db.Conn.Insert(ret.Value);
            Update();
        }
    }
    public async void Delete(Tables.Preset preset)
    {
        var ret = await dialog.DeleteConfirm();
        if (ret.IsSure)
        {
            if (!CheckCanDelete(preset))
            {
                _ = dialog.Alert(LD.MSG_PresetCannotDelete);
                return;
            }

            db.Conn.Delete(preset);
            Update();
        }
    }
    private bool CheckCanDelete(Tables.Preset preset)
    {
        var exists = db.Conn.Table<Tables.PresetRule>().Any(p => p.PresetId == preset.Id);
        return !exists;
    }
    public async void Edit(Tables.Preset preset)
    {
        var content = new PresetDialog(preset);
        var ret = await dialog.ShowDialog(content);
        if (ret.IsSure)
        {
            ret.Value.UpdateTime = DateTime.Now;
            db.Conn.Update(ret.Value);
            Update();
        }
    }
}
