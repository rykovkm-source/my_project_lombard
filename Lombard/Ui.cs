using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lombard;

/// <summary>Сообщения пользователю и разбор чисел.</summary>
public static class Ui
{
    public static void Error(string text) =>
        MessageBox.Show(text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);

    public static void Info(string text) =>
        MessageBox.Show(text, "Ломбард", MessageBoxButton.OK, MessageBoxImage.Information);

    public static bool Confirm(string text) =>
        MessageBox.Show(text, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public static bool TryMoney(string text, out decimal value) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out value) && value > 0 && value <= 100_000_000m;
}

/// <summary>Запрет ввода лишних символов: в XAML пишется local:Input.Mode="Money" или "Digits".</summary>
public static class Input
{
    public static readonly DependencyProperty ModeProperty = DependencyProperty.RegisterAttached(
        "Mode", typeof(string), typeof(Input), new PropertyMetadata("", OnModeChanged));

    public static string GetMode(DependencyObject o) => (string)o.GetValue(ModeProperty);
    public static void SetMode(DependencyObject o, string value) => o.SetValue(ModeProperty, value);

    private static void OnModeChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
    {
        if (o is not TextBox box) return;
        box.PreviewTextInput += (_, args) => args.Handled = !Allowed(args.Text, GetMode(box));
        DataObject.AddPastingHandler(box, (_, args) =>
        {
            var text = args.DataObject.GetData(typeof(string)) as string;
            if (text == null || !Allowed(text, GetMode(box))) args.CancelCommand();
        });
        // пробел не проходит через PreviewTextInput, поэтому ловим отдельно
        box.PreviewKeyDown += (_, args) => { if (args.Key == Key.Space) args.Handled = true; };
    }

    private static bool Allowed(string text, string mode) =>
        text.All(c => char.IsAsciiDigit(c) || (mode == "Money" && (c == ',' || c == '.')));
}
