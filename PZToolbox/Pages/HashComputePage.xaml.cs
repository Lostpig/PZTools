using System.Windows;
using System.IO;
using Microsoft.Win32;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Wpf.Ui;
using Wpf.Ui.Controls;
using PZToolBox.Services;
using PZToolBox.Common;
using PZToolBox.Modules;
using PZToolBox.Controls;
using Wpf.Ui.Abstractions.Controls;

namespace PZToolBox.Pages;

/// <summary>
/// HashComputePage.xaml 的交互逻辑
/// </summary>
public partial class HashComputePage : INavigableView<HashComputePageViewModel>
{
    public HashComputePageViewModel ViewModel { get; }

    public HashComputePage(HashComputePageViewModel vm)
    {
        InitializeComponent();

        ViewModel = vm;
        DataContext = this;
    }
}

public partial class HashComputePageViewModel(IContentDialogService contentDialogService, ISnackbarService snackbarService, SettingsService settingsService): ViewModelBase
{
    [ObservableProperty]
    private string _inputText = string.Empty;

    [ObservableProperty]
    private string _selectedFile = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ResultVisible))]
    private HashResult? _result;

    public Visibility ResultVisible => Result is not null ? Visibility.Visible : Visibility.Collapsed;

    [RelayCommand]
    public void OnOpenFile()
    {
        string lastPath = settingsService.LastHashComputePath;
        if (string.IsNullOrEmpty(lastPath) || !Directory.Exists(lastPath))
        {
            lastPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        OpenFileDialog openFileDialog = new()
        {
            InitialDirectory = lastPath,
            Filter = "All files (*.*)|*.*",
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
        settingsService.LastHashComputePath = Path.GetDirectoryName(SelectedFile) ?? string.Empty;
    }

    [RelayCommand]
    public async Task ComputeHashFile()
    {
        if (string.IsNullOrEmpty(SelectedFile) || !File.Exists(SelectedFile))
        {
            var uiMessageBox = Dialogs.CreateMessageBox(Translations.PleaseSelectFile);

            await uiMessageBox.ShowDialogAsync();
            return;
        }

        ProgressDialog progressDialog = new(contentDialogService.GetDialogHost(), Translations.Computing);
        Progress<(long, long)> progress = new(value =>
        {
            progressDialog.UpdateProgress(value.Item1, value.Item2);
        });

        bool isComplete = false;
        var task = progressDialog.ShowAsync();
        var cts = new CancellationTokenSource();
        var ct = cts.Token;
        _ = task.ContinueWith((res) =>
        {
            if (!isComplete) cts.Cancel();
        });

        var result = await Task.Run(() =>
        {
            return HashCompute.ComputeFileHash(SelectedFile, progress, ct);
        }, cts.Token);
        isComplete = true;

        if (!ct.IsCancellationRequested)
        {
            progressDialog.Hide(ContentDialogResult.Primary);
        } 
        else
        {
            snackbarService.Show(
                Translations.Cancelled,
                Translations.HashComputationCancelled, 
                ControlAppearance.Secondary,
                new SymbolIcon(SymbolRegular.Fluent24),
                TimeSpan.FromSeconds(3));
        }

        Result = result;
    }

    [RelayCommand]
    public async Task ComputeHashText()
    {
        if(InputText is null || InputText.Length == 0)
        {
            var uiMessageBox = Dialogs.CreateMessageBox(Translations.PleaseInputText);

            await uiMessageBox.ShowDialogAsync();
            return;
        }

        Result = HashCompute.ComputeTextHash(InputText);
    }
}
