using Avalonia.Media;
using Avalonia.Styling;
using Irihi.Avalonia.Shared.Contracts;
using PZ.RxAvalonia.DataValidations;
using PZ.Tools.Common;
using PZ.Tools.Extensions;
using System.Reactive;
using Ursa.Controls;

namespace PZ.Tools.Modules.Shared;

internal abstract class DialogContentBase<T> : PZComponent
{
    public string Title { get; set; } = "";
    public MIcon Icon { get; set; } = MIcon.Dialogue;
    public abstract PzDialogResult<T> GetResult(DialogResult buttonValue);
    public abstract bool Check(DialogResult buttonValue);
    public abstract DialogButton[] Buttons();
    protected DialogContentBase(ViewInitializationStrategy strategy = ViewInitializationStrategy.Lazy) : base(strategy) { }
    public event Action<DialogResult>? OnClose;
    protected void Close(DialogResult result)
    {
        OnClose?.Invoke(result);
    }
}
internal record PzDialogResult<T>(T Value, DialogResult Result);

internal class PzDialog<T> : ComponentBase, IDialogContext
{
    private readonly DialogContentBase<T> _content;
    private readonly AnonymousObserver<SizeChangedEventArgs> SizeChange;
    public PzDialog(DialogContentBase<T> content) : base(ViewInitializationStrategy.Lazy)
    {
        _content = content;
        _content.OnClose += (result) => Close(result);

        Initialize();

        var mw = ApplicationContext.Current.GetInstance<MainWindow>();
        MaxHeight = mw.Height * 0.8;
        SizeChange = new(e => MaxHeight = e.NewSize.Height * 0.8);
        mw.RxSizeChanged(SizeChange);
    }
    protected override Control Build()
    {
        return PzGrid(rows: "auto, 1*, auto")
            .RowSpacing(16)
            .Children(
                BuildHeader().Row(0).Margin(24, 24, 24, 0),
                new ScrollViewer().Content(_content).Padding(24, 0).Row(1),
                BuildButtons().Row(2).Margin(24, 0, 24, 24)
            );
    }

    protected StackPanel BuildHeader()
    {
        return HStackPanel(Aligns.Left)
            .Spacing(8)
            .Children(
                MaterialIcon(_content.Icon),
                PzText(_content.Title, "H5")
                    .Theme(StaticResource<ControlTheme>("TitleTextBlock"))
            );
    }
    protected StackPanel BuildButtons()
    {
        ComponentValidation? Validation = null;
        if (_content.IsRegisterDataValidation)
        {
            Validation = ComponentValidation.Get(_content);
        }

        var buttonsPanel = HStackPanel(Aligns.Right).Spacing(8);

        foreach (var btn in _content.Buttons())
        {
            var button = PzButton(btn.Text, btn.Styles ?? [])
                .OnClick(_ => TryClose(btn));
            if (Validation != null && btn.Validation)
            {
                button.IsEnabled(Validation.IsValidObservable);
            }
            buttonsPanel.Children(button);
        }

        return buttonsPanel;
    }

    private void TryClose(DialogButton btn)
    {
        if (btn.Validation && !_content.Check(btn.Value)) return;

        Close(btn.Value);
    }
    public event EventHandler<object?>? RequestClose;
    public void Close(DialogResult result)
    {
        RequestClose?.Invoke(this, _content.GetResult(result));
        SizeChange.Dispose();
    }
    public void Close()
    {
        Close(DialogResult.Cancel);
    }
}

internal class DialogButton(string text, DialogResult value)
{
    public string Text { get; set; } = text;
    public bool Validation { get; set; } = false;
    public string[] Styles { get; set; } = [];
    public DialogResult Value { get; set; } = value;

    static public DialogButton Danger(string text, DialogResult value)
    {
        return new DialogButton(text, value) { Styles = ["Danger"] };
    }
    static public DialogButton Success(string text, DialogResult value)
    {
        return new DialogButton(text, value) { Styles = ["Success"] };
    }
    static public DialogButton Tertiary(string text, DialogResult value)
    {
        return new DialogButton(text, value) { Styles = ["Tertiary"] };
    }
}
internal sealed class PzMessageBoxContent : DialogContentBase<int>
{
    private readonly string _message;
    public DialogButton[] BoxButtons;
    public PzMessageBoxContent(string message) : base()
    {
        _message = message;
        MinWidth = 300;
        MaxWidth = 600;

        BoxButtons = [
            new (LD.OK, DialogResult.OK),
        ];

        Initialize();
    }

    protected override Control Build()
    {
        return PzText(_message)
            .TextWrapping(TextWrapping.Wrap)
            .Margin(8);
    }
    public override DialogButton[] Buttons() => BoxButtons;

    public override PzDialogResult<int> GetResult(DialogResult buttonValue)
    {
        return new(0, buttonValue);
    }
    override public bool Check(DialogResult buttonValue)
    {
        return true;
    }
}

internal static class PzDialogManager
{
    public static Task<PzDialogResult<int>> Confirm(string message, string? title = null)
    {
        title ??= LD.Warning;
        var opt = ConfirmDialog(title, message);
        return ShowDialog(opt);
    }
    public static Task<PzDialogResult<int>> Alert(string message, string? title = null)
    {
        title ??= LD.Alert;
        var opt = AlertDialog(title, message);
        return ShowDialog(opt);
    }
    public static async Task<PzDialogResult<T>> ShowDialog<T>(DialogContentBase<T> content)
    {
        var semiOpts = new OverlayDialogOptions()
        {
            FullScreen = false,
            HorizontalAnchor = HorizontalPosition.Center,
            VerticalAnchor = VerticalPosition.Center,
            Mode = DialogMode.None,
            CanLightDismiss = false,
            CanDragMove = true,
            IsCloseButtonVisible = false,
            CanResize = false
        };

        var dialog = new PzDialog<T>(content);
        var result = await OverlayDialog.ShowCustomAsync<PzDialogResult<T>>(dialog, dialog, options: semiOpts);

        return result!;
    }

    public static PzMessageBoxContent ConfirmDialog(string title, string message)
    {
        return new PzMessageBoxContent(message)
        {
            Title = title,
            Icon = MIcon.Info,
            BoxButtons = [
                new("OK", DialogResult.OK),
                new("Cancel", DialogResult.Cancel) { Styles = ["Tertiary"] },
            ]
        };
    }
    public static PzMessageBoxContent AlertDialog(string title, string message)
    {
        return new PzMessageBoxContent(message)
        {
            Title = title,
            Icon = MIcon.Alert,
        };
    }
    public static PzMessageBoxContent DeleteConfirmDialog(string? title = null, string? message = null)
    {
        title ??= LD.Delete;
        message ??= LD.CFM_SureToDelete;

        return new PzMessageBoxContent(message)
        {
            Title = title,
            Icon = MIcon.Alert,
            BoxButtons = [
                new(LD.Delete, DialogResult.OK){ Styles = ["Danger"] },
                new(LD.Cancel, DialogResult.Cancel) { Styles = ["Tertiary"] },
            ]
        };
    }

    public static bool IsSureResult(DialogResult res)
    {
        return res == DialogResult.OK || res == DialogResult.Yes;
    }
}


