using System.Windows;
using Lombard.Data;

namespace Lombard.Windows;

public partial class ContractWindow : Window
{
    private readonly User _user;

    public ContractWindow(User user)
    {
        InitializeComponent();
        AppraisalBox.PreviewTextInput += Input.Money;
        LoanBox.PreviewTextInput += Input.Money;
        RateBox.PreviewTextInput += Input.Money;
        _user = user;
        ClientBox.ItemsSource = Repository.Clients();
        TypeBox.ItemsSource = Repository.ItemTypes();
        RateBox.Text = Calculator.DefaultRate.ToString();
        DuePicker.DisplayDateStart = DateTime.Today.AddDays(1);
        DuePicker.SelectedDate = DateTime.Today.AddDays(30);
    }

    private bool TryRate(out double rate)
    {
        var ok = Ui.TryMoney(RateBox.Text, out var value) && value <= 5;
        rate = (double)value;
        return ok;
    }

    // Калькулятор залога: сразу показывает, сколько клиент вернёт
    private void Calculator_Changed(object sender, EventArgs e)
    {
        if (CalculatorText == null || DuePicker == null) return; // окно ещё создаётся
        if (Ui.TryMoney(LoanBox.Text, out var loan) && TryRate(out var rate) &&
            DuePicker.SelectedDate is { } due && due > DateTime.Today)
        {
            int days = (due - DateTime.Today).Days;
            var interest = Calculator.ForDays(loan, rate, days);
            CalculatorText.Text = $"Срок: {days} дн.\nПроценты: {interest:N2} руб.\nК возврату: {loan + interest:N2} руб.";
        }
        else
            CalculatorText.Text = "Калькулятор залога: укажите сумму, ставку и срок.";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var errors = new List<string>();
        var client = ClientBox.SelectedItem as Client;
        var type = TypeBox.SelectedItem as ItemType;
        if (client == null) errors.Add("Выберите клиента.");
        if (type == null) errors.Add("Выберите категорию вещи.");
        if (NameBox.Text.Trim().Length == 0) errors.Add("Введите название вещи.");
        bool hasAppraisal = Ui.TryMoney(AppraisalBox.Text, out var appraisal);
        bool hasLoan = Ui.TryMoney(LoanBox.Text, out var loan);
        if (!hasAppraisal) errors.Add("Введите сумму оценки.");
        if (!hasLoan) errors.Add("Введите сумму займа.");
        if (hasAppraisal && hasLoan && loan > appraisal) errors.Add("Заём не может быть больше оценки.");
        if (!TryRate(out var rate)) errors.Add("Ставка: от 0 до 5 % в день.");
        if (DuePicker.SelectedDate is not { } due || due <= DateTime.Today || due > DateTime.Today.AddYears(1))
            errors.Add("Дата возврата: позже сегодняшней и не дальше чем на год.");

        if (errors.Count > 0)
        {
            Ui.Error(string.Join("\n", errors));
            return;
        }

        int id = Repository.CreateContract(client!.Id, NameBox.Text.Trim(), DescriptionBox.Text.Trim(), type!.Id,
            appraisal, loan, rate, DuePicker.SelectedDate!.Value.Date, _user);
        Ui.Info($"Залоговый билет № {id} оформлен.\nВыдайте клиенту {loan:N2} руб.");
        DialogResult = true;
    }
}
