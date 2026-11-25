using System.IO;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using PZToolBox.Common;
using PZToolBox.Modules;
using Wpf.Ui.Abstractions.Controls;

namespace PZToolBox.Pages;

/// <summary>
/// LocaleEncodingPage.xaml 的交互逻辑
/// </summary>
public partial class LocaleEncodingPage : INavigableView<LocaleEncodingPageViewModel>
{
    public LocaleEncodingPageViewModel ViewModel { get; }
    public LocaleEncodingPage(LocaleEncodingPageViewModel vm)
    {
        InitializeComponent();

        ViewModel = vm;
        DataContext = this;
    }
}


public partial class LocaleEncodingPageViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _inputText = string.Empty;

    [ObservableProperty]
    private string _outputText = string.Empty;

    [RelayCommand]
    private void ConvertText()
    {
        if (string.IsNullOrWhiteSpace(InputText))
        {
            OutputText = string.Empty;
            return;
        }

        try
        {
            OutputText = LocaleEncoding.ConvertEncoding(InputText, LocaleEncoding.GB2312PageCode, LocaleEncoding.ShiftJisPageCode);
        }
        catch (Exception ex)
        {
            OutputText = string.Empty;
            var msgBox = Dialogs.CreateMessageBox(ex.Message, Translations.Error);
            msgBox.ShowDialogAsync().ConfigureAwait(false);
        }
    }

    [ObservableProperty]
    private string _selectedPath = string.Empty;

    [RelayCommand]
    private void SelectDirectory()
    {
        OpenFolderDialog openFolderDialog = new()
        {
            Multiselect = false,
            // InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };

        if (openFolderDialog.ShowDialog() != true)
        {
            return;
        }

        if (!Directory.Exists(openFolderDialog.FolderName))
        {
            return;
        }

        SelectedPath = openFolderDialog.FolderName;
    }
    [RelayCommand]
    private async Task ConvertDirectory()
    {
        if (string.IsNullOrEmpty(SelectedPath) || !Directory.Exists(SelectedPath))
        {
            var msgBox = Dialogs.CreateMessageBox(Translations.PleaseSelectDirectory);

            await msgBox.ShowDialogAsync();
            return;
        }

        try
        {
            var records = LocaleEncoding.ConvertDirectory(SelectedPath, LocaleEncoding.GB2312PageCode, LocaleEncoding.ShiftJisPageCode);
            WriteRecords(records, Path.Combine(SelectedPath, "pztoolbox_converted_records.txt"));

            var msgBox = Dialogs.CreateMessageBox(string.Format(Translations.ConvertedPathes, records.Count));
            await msgBox.ShowDialogAsync();
        }
        catch (Exception ex)
        {
            OutputText = string.Empty;
            var msgBox = Dialogs.CreateMessageBox(ex.Message, Translations.Error);
            await msgBox.ShowDialogAsync();
        }
    }

    [RelayCommand]
    private async Task UndoConvert()
    {
        if (string.IsNullOrEmpty(SelectedPath) || !Directory.Exists(SelectedPath))
        {
            await Dialogs.CreateMessageBox(Translations.PleaseSelectDirectory).ShowDialogAsync();
            return;
        }

        var recordsFile = Path.Combine(SelectedPath, "pztoolbox_converted_records.txt");
        if (!File.Exists(recordsFile))
        {
            await Dialogs.CreateMessageBox(Translations.RecordsNotFound).ShowDialogAsync();
            return;
        }

        int count = 0;
        var records = ReadRecords(recordsFile);
        foreach (var record in records)
        {
            if (Directory.Exists(record.Converted))
            {
                Directory.Move(record.Converted, record.Original);
                count++;
                continue;
            }

            if (File.Exists(record.Converted))
            {
                File.Move(record.Converted, record.Original);
                count++;
            }
        }

        File.Delete(recordsFile);

        var msgBox = Dialogs.CreateMessageBox(string.Format(Translations.UndoConvertedPathes, count));
        await msgBox.ShowDialogAsync();
    }

    private void WriteRecords(List<ConvertRecord> records, string filePath)
    {
        using var writer = new StreamWriter(filePath);
        foreach (var record in records)
        {
            writer.WriteLine($"{record.Original} -> {record.Converted}");
        }
    }
    private List<ConvertRecord> ReadRecords(string filePath)
    {
        var records = new List<ConvertRecord>();
        if (!File.Exists(filePath))
        {
            return records;
        }

        using var reader = new StreamReader(filePath);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            var parts = line.Split(" -> ");
            if (parts.Length == 2)
            {
                records.Add(new ConvertRecord(parts[0], parts[1]));
            }
        }

        records.Reverse();
        return records;
    }
}