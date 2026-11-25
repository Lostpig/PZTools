using Avalonia.Styling;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Extension;
using PZ.RxAvalonia.Shared.Dialog;
using PZ.FFmpegTool.Services;


namespace PZ.FFmpegTool.Modules.Settings;

internal class VariantsDialog : DialogContentBase<int>
{
    protected override StyleGroup? BuildStyles() => Shared.Styles.ListStyles();
    protected override Control Build()
    {
        return PzGrid(rows: "50, *")
            .Children(
                HStackPanel().Row(0)
                    .Spacing(8)
                    .Margin(0, 8)
                    .Children(
                        PzText(LL.Feat.Variants, "H4")
                            .Align(Aligns.Bottom)
                            .Theme(StaticResource<ControlTheme>("TitleTextBlock"))
                    ),
                new ScrollViewer().Row(1)
                    .Content(
                        new ItemsControl()
                            .ItemsPanel(VStackPanel().Spacing(4))
                            .ItemsSource(() => Variants)
                            .ItemTemplate<KeyValuePair<string, string>, ItemsControl>(VariantItemTemplate)
                    )
            );
    }
    private static Grid VariantItemTemplate(KeyValuePair<string, string> item)
    {
        return PzGrid(cols: "150, *")
            .Classes("ListRow")
            .Children(
                PzText(item.Key).Col(0),
                PzText(item.Value).Col(1)
            );
    }

    private readonly IEnumerable<KeyValuePair<string, string>> Variants;
    public VariantsDialog(VariantsService variants) : base()
    {
        Width = 480;
        Height = 480;
        Title = LL.Feat.Variants;
        Variants = variants.GetAll() ?? [];
    }

    public override DialogReturn<int> GetReturn(Uc.DialogResult buttonValue)
    {
        return new DialogReturn<int>(0, buttonValue);
    }
    public override bool Check(Uc.DialogResult buttonValue) => true;
    public override DialogButton[] Buttons()
    {
        return [
            new DialogButton(LL.Base.Close, Uc.DialogResult.None)
        ];
    }
}

