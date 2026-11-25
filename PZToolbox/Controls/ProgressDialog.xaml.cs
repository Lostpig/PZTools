using CommunityToolkit.Mvvm.ComponentModel;
using PZToolBox.Common;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace PZToolBox.Controls;

/// <summary>
/// ProgressDialog.xaml 的交互逻辑
/// </summary>
public partial class ProgressDialog : ContentDialog
{
    public ProgressDialogViewModel ViewModel { get; }
    public ProgressDialog(ContentPresenter? contentPresenter, string caption) : base(contentPresenter)
    {
        InitializeComponent();

        ViewModel = new ProgressDialogViewModel()
        {
            Caption = caption
        };
        DataContext = ViewModel;

        CloseButtonText = Translations.Cancel;
    }

    public void UpdateProgress(double value, double max)
    {
        ViewModel.ProgressMax = max;
        ViewModel.ProgressValue = value;
    }
}

public partial class ProgressDialogViewModel: ViewModelBase
{
    [ObservableProperty]
    private string _caption = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Percent))]
    private double _progressValue = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Percent))]
    private double _progressMax = 100;

    public string Percent => ProgressMax == 0 ? "0%" : $"{(ProgressValue / ProgressMax * 100):F1}%";
}
