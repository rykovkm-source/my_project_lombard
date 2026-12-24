using System.Globalization;
using System.Windows;
using System.Windows.Input;

namespace Lombard;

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

// Запрет ввода лишних символов в числовых полях
public static class Input
{
    public static void Digits(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(char.IsAsciiDigit);

    public static void Money(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(c => char.IsAsciiDigit(c) || c == ',' || c == '.');
}
