using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using ES3CheatCryptr.Common;
using System.Reactive.Subjects;

namespace ES3CheatCryptr;

internal class MainView(PzNotification notification) : ComponentBase(ViewInitializationStrategy.Lazy)
{
    private readonly MainViewModel Vm = new(notification);
    private Border BuildDecryptPanel()
    {
        var content = PzGrid(cols: "150, *, 200", rows: "auto, auto, auto")
        .RowSpacing(8)
        .Children(
            PzText("File").Cell(0, 0),
            PzTextBox(Vm.deFilePath).IsReadOnly(true).Cell(1, 0),
            PzButton("Browse").Cell(2, 0).OnClick(Vm.BrowseDecryptFile),

            PzText("Password").Cell(0, 1),
            PzTextBox(Vm.dePassword).Cell(1, 1),

            PzButton("Decrypt").OnClick(Vm.DecryptFile).Cell(0, 2)
        );

        return new Border()
            .BorderThickness(0, 0, 0, 1)
            .BorderBrush(StaticColor("SemiColorBorder"))
            .Padding(16)
            .Child(
                VStackPanel().Children(
                    PzText("Decrypt ES3 Save File", "H4")
                        .Theme(StaticResource<ControlTheme>("TitleTextBlock"))
                        .Margin(0, 16),
                    content
                )
            );
    }
    private Border BuildEncryptPanel()
    {
        var content = PzGrid(cols: "150, *, 200", rows: "auto, auto, auto")
            .RowSpacing(8)
            .Children(
                PzText("File").Cell(0, 0),
                PzTextBox(Vm.enFilePath).IsReadOnly(true).Cell(1, 0),
                PzButton("Browse").Cell(2, 0).OnClick(Vm.BrowseEncryptFile),

                PzText("Password").Cell(0, 1),
                PzTextBox(Vm.enPassword).Cell(1, 1),

                PzButton("Encrypt").OnClick(Vm.EncryptFile).Cell(0, 2)
            );

        return new Border()
        .BorderThickness(0, 0, 0, 1)
        .BorderBrush(StaticColor("SemiColorBorder"))
        .Padding(16)
        .Child(
            VStackPanel().Children(
                PzText("Encrypt ES3 Save File", "H4")
                    .Theme(StaticResource<ControlTheme>("TitleTextBlock"))
                    .Margin(0, 16),
                content
            )
        );
    }

    protected override Control Build()
    {
        return new Panel()
            .Children(
                PzGrid(rows: "auto, auto")
                .RowSpacing(8)
                .Children(
                    BuildDecryptPanel().Row(0),
                    BuildEncryptPanel().Row(1)
                )
            );
    }
}

internal class MainViewModel(PzNotification notification)
{
    private readonly PzNotification Notification = notification;
    public BehaviorSubject<string?> deFilePath = new("");
    public BehaviorSubject<string?> dePassword = new("");
    public BehaviorSubject<string?> enFilePath = new("");
    public BehaviorSubject<string?> enPassword = new("");

    public async void BrowseDecryptFile(RoutedEventArgs args)
    {
        var result = await MainWindow.Singoleton.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = "Select ES3 Save File",
            FileTypeFilter = [new("EasySave3 file") { Patterns = ["*.es3"] }],
            AllowMultiple = false,
        });

        if (result.Count >= 1)
        {
            deFilePath.OnNext(result[0].Path.LocalPath);
        }
    }
    public async void BrowseEncryptFile(RoutedEventArgs args)
    {
        var result = await MainWindow.Singoleton.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = "Select Json File",
            FileTypeFilter = [new("Json file") { Patterns = ["*.json"] }],
            AllowMultiple = false,
        });

        if (result.Count >= 1)
        {
            enFilePath.OnNext(result[0].Path.LocalPath);
        }
    }

    private static async Task<string> SelectSavePath(string ext)
    {
        var file = await MainWindow.Singoleton.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save",
            SuggestedFileName = $"{DateTime.Now:yyyyMMddHHmmss}.{ext}",
            DefaultExtension = ext,
        });

        if (file is not null)
        {
            return file.Path.LocalPath;
        }

        return string.Empty;
    }
    public async void DecryptFile(RoutedEventArgs args)
    {
        var filePath = deFilePath.Value;
        var password = dePassword.Value;
        if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(password))
        {
            return;
        }

        var savePath = await SelectSavePath("json");
        if (string.IsNullOrEmpty(savePath)) return;

        try
        {
            using var inputStream = File.OpenRead(filePath);
            using var outputStream = File.OpenWrite(savePath);

            ES3Crypto.Decrypt(inputStream, outputStream, password);
            Notification.Success("Decryption successful!", "Success");
        }
        catch (Exception ex)
        {
            Notification.Error($"Decryption failed: {ex.Message}", "Error");
        }
    }

    public async void EncryptFile(RoutedEventArgs args)
    {
        var filePath = enFilePath.Value;
        var password = enPassword.Value;
        if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(password))
        {
            return;
        }
        var savePath = await SelectSavePath("json");
        if (string.IsNullOrEmpty(savePath)) return;

        try
        {
            using var inputStream = File.OpenRead(filePath);
            using var outputStream = File.OpenWrite(savePath);
            ES3Crypto.Encrypt(inputStream, outputStream, password);
            Notification.Success("Encryption successful!", "Success");
        }
        catch (Exception ex)
        {
            Notification.Error($"Encryption failed: {ex.Message}", "Error");
        }
    }
}
