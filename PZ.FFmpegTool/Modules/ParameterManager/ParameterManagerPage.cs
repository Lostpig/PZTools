using Avalonia.Controls.Primitives;
using Avalonia.Media;
using PZ.FFmpegTool.Modules.Shared;
using PZ.RxAvalonia.Reactive;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Extension;
using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace PZ.FFmpegTool.Modules.ParameterManager;

using AvColor = Avalonia.Media.Color;
using SysColor = System.Drawing.Color;

internal sealed class ParameterManagerPage(ParameterManagerPageModel Model) : PZPage
{
    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();
    private HeaderedContentControl BuildPresetPanel()
    {
        return new HeaderedContentControl()
            .Header(() => "Presets")
            .Theme(StaticTheme("GroupBox"))
            .Content(
                PzGrid(rows: "*, auto")
                .Children(
                    new ScrollViewer().Row(0)
                    .Content(
                        new ListBox()
                            .ItemsSourceEx(Model.Presets)
                            .ItemTemplate<FFMpegPreset>(p => PzText(p?.Name ?? ""))
                            .SelectedValueEx(Model.SelectedPreset)
                    ),
                    HStackPanel().Row(1)
                    .Children(
                        IconButton(MIcon.Add, () => LL.Feat.Add).OnClick(_ => Model.AddPreset())
                    )
                )
            );
    }

    private static readonly string ParamListCol = "150, *, 200";
    private HeaderedContentControl BuildParametersPanel()
    {
        return new HeaderedContentControl()
            .Header(() => "Parameters")
            .Theme(StaticTheme("GroupBox"))
            .Content(
                PzGrid(rows: "auto, *, auto")
                .Children(
                    PzGrid(cols: ParamListCol).Row(0)
                    .Classes("ListRowHeader")
                    .Children(
                        PzText(() => "Label").Col(0).TextAlignment(TextAlignment.Left),
                        PzText(() => "Paramters").Col(1),
                        PzText(() => LL.Feat.Action).Col(2).Align(Aligns.HCenter)
                    ),
                    new ScrollViewer().Row(1)
                    .Content(
                        new ItemsControl()
                        .ItemsPanel(VStackPanel(Aligns.HStretch).Spacing(5))
                        .ItemsSource(Model.SelectedPreset.Select(p => p?.Parameters ?? []))
                        .ItemTemplate<FFMpegParameter, ItemsControl>(ItemTemplate)
                    ),
                    new DockPanel().Row(2)
                    .LastChildFill(false)
                    .HorizontalSpacing(8)
                    .Children(
                        IconButton(MIcon.Export, "Save", classes: "Success").Dock(Dock.Left),
                        IconButton(MIcon.Import, "Load", classes: "Warning").Dock(Dock.Left),
                        IconButton(MIcon.Delete, "Delete", classes: "Danger").Dock(Dock.Left),
                        IconButton(MIcon.Add).Dock(Dock.Right)
                    )
                )
            );
    }
    private Grid ItemTemplate(FFMpegParameter item)
    {
        var c = AvColor.FromArgb(63, item.Color.R, item.Color.G, item.Color.B);

        return PzGrid(cols: ParamListCol)
            .Classes("ListRow")
            .Background(new SolidColorBrush(c))
            .Children(
                PzText(item.Label).Col(0),
                PzText(item.Command).Col(1),
                HStackPanel(Aligns.HCenter).Col(4).Spacing(10).Children(
                    IconButton(MIcon.Edit).OnClick(_ => Model.EditParameter(item)),
                    IconButton(MIcon.Delete, classes: "Danger").OnClick(_ => Model.DeleteParameter(item))
                )
            );
    }

    protected override Control Build()
    {
        return PzGrid(cols: "200, *")
            .ColumnSpacing(8)
            .Children(
                BuildPresetPanel().Col(0),
                BuildParametersPanel().Col(1)
            );
    }
}

internal sealed class ParameterManagerPageModel : PZPageModel
{
    public ReactiveList<FFMpegPreset> Presets { get; init; } = [];
    public BehaviorSubject<FFMpegPreset?> SelectedPreset { get; init; } = new(null);

    public ParameterManagerPageModel()
    {
        // test
        for(int i = 0; i < 20; i++)
        {
            var p = new FFMpegPreset();
            p.Name = $"Preset {i + 1}";
            p.Parameters = [
                    new FFMpegParameter() {
                        Label = "xxx1",
                        Command = "-g 22 -b 88 -c 99",
                        Color = SysColor.FromArgb(255, 255, 0, 0)
                    },
                    new FFMpegParameter() {
                        Label = "xxx2",
                        Command = "-g 22 -b 88 -c 99",
                        Color = SysColor.FromArgb(255, 0, 255, 0)
                    },
                    new FFMpegParameter() {
                        Label = "xxx3",
                        Command = "-g 22 -b 88 -c 99",
                        Color = SysColor.FromArgb(255, 0, 0, 255)
                    },
                    new FFMpegParameter() {
                        Label = "xxx4",
                        Command = "-g 22 -b 88 -c 99",
                    }
                ];

            Presets.Add(p);
        }
        SelectedPreset.OnNext(Presets[0]);
    }

    public void AddPreset()
    {
        Presets.Add(new FFMpegPreset() { Name = "New preset" });
    }
    public void EditParameter(FFMpegParameter item)
    {

    }
    public void DeleteParameter(FFMpegParameter item)
    {

    }
}
