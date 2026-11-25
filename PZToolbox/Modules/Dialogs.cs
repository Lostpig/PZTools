using Wpf.Ui.Controls;

namespace PZToolBox.Modules;

internal class Dialogs
{
    public static MessageBox CreateMessageBox(string content, string? title = null) 
    {
        title = title ?? Translations.Info;
        return new MessageBox()
        {
            Title = title,
            Content = content,
            CloseButtonText = Translations.Close,
            MinWidth = 320,
            MinHeight = 220,
        };
    }
}
