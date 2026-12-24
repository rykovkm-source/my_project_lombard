using System.Windows;

namespace Lombard.Windows;

// Маленькое окно для ввода одного числа
public partial class ValueWindow : Window
{
    public decimal Value { get; private set; }

    public ValueWindow(string title, string prompt, string initial, string mode)
    {
        InitializeComponent();
        Title = title;
        PromptText.Text = prompt;
        if (mode == "Digits") ValueBox.PreviewTextInput += Input.Digits;
        else ValueBox.PreviewTextInput += Input.Money;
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
