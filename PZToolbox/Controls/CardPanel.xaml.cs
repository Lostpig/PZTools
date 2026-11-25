using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace PZToolBox.Controls;

/// <summary>
/// CardPanel.xaml 的交互逻辑
/// </summary>
[ContentProperty(nameof(InnerContent))]
public partial class CardPanel : UserControl
{
    public CardPanel()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty HeaderTextProperty = DependencyProperty.Register(
        nameof(HeaderText),
        typeof(string),
        typeof(CardPanel),
        new PropertyMetadata(null)
    );
    public static readonly DependencyProperty InnerContentProperty = DependencyProperty.Register(
        nameof(InnerContent),
        typeof(object),
        typeof(CardPanel),
        new PropertyMetadata(null)
    );

    public string? HeaderText
    {
        get => (string?)GetValue(HeaderTextProperty);
        set => SetValue(HeaderTextProperty, value);
    }
    public object? InnerContent
    {
        get => GetValue(InnerContentProperty);
        set => SetValue(InnerContentProperty, value);
    }
}
