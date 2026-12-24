using System.Windows;

namespace Lombard.Windows;

/// <summary>Маленькое окно для ввода одного числа (сумма, цена, количество дней).</summary>
public partial class ValueWindow : Window
{
    public decimal Value { get; private set; }

    public ValueWindow(string title, string prompt, string initial, string mode)
    {
        InitializeComponent();
        Title = title;
        PromptText.Text = prompt;
        Input.SetMode(ValueBox, mode);
        ValueBox.Text = initial;
        ValueBox.Focus();
        ValueBox.SelectAll();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.TryMoney(ValueBox.Text, out var value))
        {
            Ui.Error("Введите число больше нуля.");
            return;
        }
        Value = value;
        DialogResult = true;
    }
}
