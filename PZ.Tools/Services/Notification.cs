using Avalonia.Controls.Notifications;
using PZ.Tools.Common;
using System.Diagnostics;

namespace PZ.Tools.Services;

internal class NotificationService
{
    private WindowNotificationManager? _manager = null;
    private WindowNotificationManager? GetManager()
    {
        if (_manager != null) return _manager;

        try
        {
            var mw = ApplicationContext.Current.GetInstance<MainWindow>();
            _manager = new WindowNotificationManager(mw)
            {
                Position = NotificationPosition.BottomRight,
                MaxItems = 3
            };
            return _manager;
        }
        catch
        {
            Debug.WriteLine("NotificationService: MainWindow not found, notifications will not be shown.");
            return null;
        }
    }
    public void ShowNotification(string title, string message, NotificationType type, int time = 3)
    {
        var manager = GetManager();
        manager?.Show(new Notification(title, message, type, TimeSpan.FromSeconds(time)));
    }
    public void Initialize(Window window)
    {
        _manager = new WindowNotificationManager(window)
        {
            Position = NotificationPosition.BottomRight,
            MaxItems = 3
        };
    }

    public void Error(string message, string? title = null) =>
        ShowNotification(title ?? "Error", message, NotificationType.Error);
    public void Warning(string message, string? title = null) =>
        ShowNotification(title ?? "Warning", message, NotificationType.Warning);
    public void Info(string message, string? title = null) =>
        ShowNotification(title ?? "Info", message, NotificationType.Information);
    public void Success(string message, string? title = null) =>
        ShowNotification(title ?? "Success", message, NotificationType.Success);
}
