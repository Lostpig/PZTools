using PZ.RxAvalonia.Shared.Service;
using PZ.Tools.Modules.Shared;
using PZ.Tools.Services;
using System.Diagnostics;
using System.Reactive.Subjects;

namespace PZ.Tools.Modules.Dev;

internal sealed class DevPage : PZPage
{
    private Grid BuildGridRow(string text)
    {
        var grid = PzGrid("auto, 10, 1*");

        // grid.ColumnDefinitions = new();
        // grid.ColumnDefinitions.AddRange(
        //         GridLength.ParseLengths("auto, 10, 1*").Select(x => new ColumnDefinition(x))
        //     );
        // 
        // grid.ColumnDefinitions = [.. GridLength.ParseLengths("auto, 10, 1*").Select(x => new ColumnDefinition(x))];

        grid.ColSharedGroup(0, "A");

        grid.Children(
            PzText(text).Col(0),
            new TextBox().Col(2)
        );

        return grid;
    }
    protected override Control Build()
    {
        return VStackPanel(Aligns.Left)
            .Width(300)
            .Spacing(12)
            .Grid_IsSharedSizeScope(true)
            .Children(
                BuildGridRow("AAA"),
                BuildGridRow("XXX_BBB_CCC"),
                BuildGridRow("FFFFF"),
                PzButton("Text").OnClick(_ => FireTest()),
                PzButton("Show Progress").OnClick(_ => ShowProgress()),
                HStackPanel().Spacing(8).Children(
                    children: Routes.Pages
                        .Select(p => PzButton("Goto " + p.PageName).OnClick(_ => GotoPage(p.Key)))
                        .ToArray()
                ),
                HStackPanel().Spacing(8).Children(
                    PzText("Enable Debug"),
                    new CheckBox().IsCheckedEx(EnableDebug)
                )
            );
    }

    private readonly PageRouter _router ;
    private readonly DialogService _dialog ;
    private BehaviorSubject<bool> EnableDebug { get; }

    public DevPage(PageRouter router, DialogService dialog, VariantsService variants)
    {
        _router = router;
        _dialog = dialog;

        if (!variants.GetVariant("EnableDebug", out bool enableDebug)) enableDebug = false;
        EnableDebug = new(enableDebug);

        EnableDebug.Subscribe(e => variants.SetVariant("EnableDebug", e));
    }

    private void FireTest()
    {
        if (Child is StackPanel sp)
        {
            foreach (var c in sp.Children)
            {
                if (c is Grid cgg)
                {
                    foreach (var col in cgg.ColumnDefinitions)
                    {
                        Debug.WriteLine(col.SharedSizeGroup ?? "None");
                    }
                }
            }
        }
    }
    private async void ShowProgress()
    {
        var progressDialog = new ProgressDialog("Test Progress");
        _ = _dialog.ShowDialog(progressDialog);

        await Task.Delay(1000);
        progressDialog.Percent.OnNext(33);
        progressDialog.Infomation.OnNext("Test infomation: 33% - 33 / 100");
        progressDialog.Duration.OnNext(TimeSpan.FromMilliseconds(685024579));
    }

    private void GotoPage(string key)
    {
        var p = Routes.Pages.FirstOrDefault(p => p.Key == key);
        if (p != null)
        {
            _router.RouteTo(p);
        }
    }
}

