using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Lombard.Data;
using Microsoft.Win32;

namespace Lombard.Views;

public partial class ReportsView : UserControl
{
    private List<Operation> _operations = [];

    public ReportsView()
    {
        InitializeComponent();
        FromPicker.SelectedDate = DateTime.Today.AddMonths(-2);
        ToPicker.SelectedDate = DateTime.Today;
        Build();
    }

    private void Build_Click(object sender, RoutedEventArgs e) => Build();

    private void Build()
    {
        if (FromPicker.SelectedDate is not { } from || ToPicker.SelectedDate is not { } to || from > to)
        {
            Ui.Error("Проверьте даты: начало периода не должно быть позже конца.");
            return;
        }
        _operations = Repository.Operations(from, to);
        Grid.ItemsSource = _operations;

        decimal Sum(string kind) => _operations.Where(o => o.Kind == kind).Sum(o => o.Amount);
        var issued = Sum(Operation.Issue);
        var interest = _operations.Sum(o => o.Interest);
        var penalty = _operations.Sum(o => o.Penalty);
        var repaid = _operations.Where(o => o.Kind is Operation.Redemption or Operation.Partial).Sum(o => o.Principal);
        var sales = Sum(Operation.Sale);

        TotalsText.Text =
            $"Выдано займов: {issued:N2} руб.     Возвращено основного долга: {repaid:N2} руб.\n" +
            $"Получено процентов: {interest:N2} руб.     Получено пеней: {penalty:N2} руб.     Продажи: {sales:N2} руб.\n" +
            $"Движение денег за период (поступления минус выдачи): {repaid + interest + penalty + sales - issued:N2} руб.";
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "CSV (для Excel)|*.csv", FileName = "Отчет_ломбарда.csv" };
        if (dialog.ShowDialog() != true) return;

        var text = new StringBuilder("Дата;Договор;Операция;Сумма;Долг;Проценты;Пени;Сотрудник\n");
        foreach (var o in _operations)
            text.AppendLine($"{o.Date:dd.MM.yyyy};{o.ContractId};{o.Kind};{o.Amount:F2};{o.Principal:F2};{o.Interest:F2};{o.Penalty:F2};{o.UserLogin}");
        try
        {
            File.WriteAllText(dialog.FileName, text.ToString(), new UTF8Encoding(true));
            Ui.Info("Отчёт сохранён.");
        }
        catch (IOException ex)
        {
            Ui.Error("Не удалось сохранить файл (возможно, он открыт в Excel).\n" + ex.Message);
        }
    }
}
