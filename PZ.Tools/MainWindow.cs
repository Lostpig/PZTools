using Avalonia.Styling;
using Avalonia.Threading;
using Material.Icons.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using PZ.Tools.Extensions;
using PZ.Tools.Modules.Shared;
using PZ.Tools.Services;
using System.Diagnostics;
using System.Reactive.Linq;
using Ursa.Controls;

namespace PZ.Tools;

internal class MainWindow : UrsaWindow
{
    private readonly VariantsService variants;
    private readonly BroadcastService broadcast;

    public MainWindow(IServiceProvider provider) : base()
    {
        // var icon = AssetLoader.Open(new Uri($"avares://PZRecorder.Desktop/pz-recorder-icon.ico"));
        // Icon = new WindowIcon(icon);
        Title = "PZTools";

        MinHeight = 720;
        MinWidth = 720;

        variants = provider.GetRequiredService<VariantsService>();
        broadcast = provider.GetRequiredService<BroadcastService>();
        var notification = provider.GetRequiredService<NotificationService>();
        notification.Initialize(this);

        Activated += OnActivated;
        Observable
            .FromEventPattern<EventHandler<WindowResizedEventArgs>, WindowResizedEventArgs>(h => Resized += h, h => Resized -= h)
            .Throttle(TimeSpan.FromSeconds(0.3))
            .Subscribe(_ => Dispatcher.UIThread.Post(WindowResized));
        Observable
            .FromEventPattern<EventHandler<PixelPointEventArgs>, PixelPointEventArgs>(h => PositionChanged += h, h => PositionChanged -= h)
            .Throttle(TimeSpan.FromSeconds(0.3))
            .Subscribe(e => OnPositionChanged(e.EventArgs));
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        ApplyVariants();
    }
    private void ApplyVariants()
    {
        var size = variants.GetVariant("window_size");
        if (!string.IsNullOrWhiteSpace(size))
        {
            string[] sz = size.Split(',');
            if (sz.Length == 2)
            {
                Width = double.TryParse(sz[0], out var w) ? w : 1280;
                Height = double.TryParse(sz[1], out var h) ? h : 720;
            }
        }

        var position = variants.GetVariant("window_position");
        if (string.IsNullOrWhiteSpace(position))
        {
            string[] ps = position.Split(',');
            if (ps.Length == 2 && int.TryParse(ps[0], out var x) && int.TryParse(ps[1], out var y))
            {
                Position = new(x, y);
            }
        }

        string? maximize = variants.GetVariant("window_maximize");
        if (maximize == "1")
        {
            WindowState = WindowState.Maximized;
        }
    }
    private void WindowResized()
    {
        string size = $"{Width},{Height}";
        variants.SetVariant("window_size", size);

        var maximized = WindowState == WindowState.Maximized ? "1" : "0";
        variants.SetVariant("window_maximize", maximized);

        Debug.WriteLine($"window resized: size = {size}, maximize = {maximized}");
    }
    private void OnPositionChanged(PixelPointEventArgs e)
    {
        string position = $"{e.Point.X},{e.Point.Y}";
        variants.SetVariant("window_position", position);

        Debug.WriteLine($"window positoon changed: {position}");
    }
    private void OnActivated(object? sender, EventArgs e)
    {
        broadcast.Publish(BroadcastEvent.WindowActivated);
    }

    public void SetView(PZComponent view)
    {
        Content = view;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        variants.Close();
    }
}
