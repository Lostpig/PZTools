using Avalonia.Platform;
using ES3CheatCryptr.Common;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using System.Reflection;
using System.Text;
using Ursa.Controls;

namespace ES3CheatCryptr;

internal class MainWindow : UrsaWindow
{
    static private MainWindow? _singoleton;
    static public MainWindow Singoleton { 
        get
        {
            if (_singoleton == null)
            {
                throw new InvalidOperationException("MainWindow is not initialized yet.");
            }
            return _singoleton;
        }
    }

    public MainWindow() : base()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3);
#if DEBUG
        version += " (Debug)";
#endif

        Title = "ES3 Cheat Cryptr " + version;

        MinHeight = 720;
        MinWidth = 1280;

        _singoleton = this;
    }

    public void BuildContent(PzNotification notification)
    {
        Content = new MainView(notification);
    }
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        Environment.Exit(0);
    }
}
