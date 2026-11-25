using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using PZToolBox.Common;
using PZToolBox.Modules;
using PZToolBox.Services;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui;
using Wpf.Ui.Abstractions.Controls;
using Wpf.Ui.Controls;

namespace PZToolBox.Pages;

/// <summary>
/// QRCodePage.xaml 的交互逻辑
/// </summary>
public partial class QRCodePage : INavigableView<QRCodePageViewModel>
{
    public QRCodePageViewModel ViewModel { get; }
    public QRCodePage(QRCodePageViewModel vm)
    {
        InitializeComponent();

        ViewModel = vm;
        DataContext = this;
    }
}

public partial class QRCodePageViewModel(ISnackbarService snackbarService, SettingsService settingsService) : ViewModelBase
{
    [ObservableProperty]
    private string _selectedFile = string.Empty;

    [ObservableProperty]
    private string _resultText = string.Empty;

    [ObservableProperty]
    private string _inputText = string.Empty;

    private Bitmap? _bitmap = null;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ImageVisible))]
    [NotifyPropertyChangedFor(nameof(ImageSize))]
    private ImageSource? _imgSource = null;

    public double ImageSize => ImgSource?.Width ?? 240;
    public Visibility ImageVisible => ImgSource is not null ? Visibility.Visible : Visibility.Collapsed;

    public List<int> ErrorCorrections { get; init; } = [7, 15, 25, 30];
    [ObservableProperty]
    public int _selectedErrorCorrection = 15;

    [RelayCommand]
    public void OnOpenFile()
    {
        string lastPath = settingsService.LastQrcodePath;
        if (string.IsNullOrEmpty(lastPath) || !Directory.Exists(lastPath))
        {
            lastPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        OpenFileDialog openFileDialog = new()
        {
            InitialDirectory = lastPath,
            Filter = "Image files |*.png;*.bmp;*.jpg;*.jpeg;*.gif;",
        };

        if (openFileDialog.ShowDialog() != true)
        {
            return;
        }

        if (!File.Exists(openFileDialog.FileName))
        {
            return;
        }

        SelectedFile = openFileDialog.FileName;
        settingsService.LastQrcodePath = Path.GetDirectoryName(SelectedFile) ?? string.Empty;
    }

    [RelayCommand]
    public async Task ReadQRCode()
    {
        if (string.IsNullOrEmpty(SelectedFile) || !File.Exists(SelectedFile))
        {
            var uiMessageBox = Dialogs.CreateMessageBox(Translations.PleaseSelectFile);

            await uiMessageBox.ShowDialogAsync();
            return;
        }

        try
        {
            var result = QRCode.ReadQrCode(SelectedFile);
            if (result is null)
            {
                ResultText = Translations.ImageNotAvailable;
            }
            else
            {
                ResultText = result;
            }
        }
        catch (Exception ex)
        {
            var uiMessageBox = Dialogs.CreateMessageBox(ex.Message, Translations.Error);
            await uiMessageBox.ShowDialogAsync();
        }
    }

    [RelayCommand]
    public async Task CreateQRCodeImage()
    {
        if (string.IsNullOrEmpty(InputText))
        {
            var uiMessageBox = Dialogs.CreateMessageBox(Translations.PleaseInputText);

            await uiMessageBox.ShowDialogAsync();
            return;
        }

        if (_bitmap is not null)
        {
            _bitmap.Dispose();
            _bitmap = null;
        }

        _bitmap = QRCode.GenerateQrCode(InputText, SelectedErrorCorrection);
        RenderingImage();
    }
    private void RenderingImage()
    {
        if (_bitmap is null)
        {
            ImgSource = null;
            return;
        }

        using MemoryStream memory = new();
        _bitmap.Save(memory, System.Drawing.Imaging.ImageFormat.Bmp);
        memory.Position = 0;
        BitmapImage bitmapImage = new();
        bitmapImage.BeginInit();
        bitmapImage.StreamSource = memory;
        bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
        bitmapImage.EndInit();
        bitmapImage.Freeze();
        ImgSource = bitmapImage;
    }
    [RelayCommand]
    public async Task SaveQRCodeImage()
    {
        if (_bitmap is null)
        {
            var uiMessageBox = Dialogs.CreateMessageBox(Translations.ImageNotAvailable);

            await uiMessageBox.ShowDialogAsync();
            return;
        }

        SaveFileDialog saveFileDialog = new()
        {
            Filter = "PNG Image (*.png)|*.png;",
            FileName = "qrcode.png",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        };

        if (saveFileDialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            _bitmap.Save(saveFileDialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
            snackbarService.Show(Translations.Info, 
                Translations.ImageSaved, 
                ControlAppearance.Info, 
                null,
                TimeSpan.FromSeconds(2));
        }
        catch (Exception ex)
        {
            var uiMessageBox = Dialogs.CreateMessageBox(ex.Message, Translations.Error);
            await uiMessageBox.ShowDialogAsync();
        }
    }
}

