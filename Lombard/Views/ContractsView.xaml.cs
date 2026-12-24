using System.Windows;
using System.Windows.Controls;
using Lombard.Data;
using Lombard.Windows;

namespace Lombard.Views;

public partial class ContractsView : UserControl
{
    private const string AllStatuses = "Все";
    private readonly User _user;
    private List<Contract> _all = [];

    public ContractsView(User user)
    {
        InitializeComponent();
        _user = user;
        StatusBox.ItemsSource = new[] { AllStatuses, Contract.Active, Contract.Overdue, Contract.Redeemed, Contract.Auction, Contract.Sold };
        StatusBox.SelectedIndex = 0;
        Reload();
    }

    private Contract? Selected => Grid.SelectedItem as Contract;

    private void Reload()
    {
        _all = Repository.Contracts();
        Filter();
    }

    private void Filter()
    {
        if (StatusBox.SelectedItem is not string status) return;
        var text = SearchBox.Text.Trim();
        Grid.ItemsSource = _all
            .Where(c => status == AllStatuses || c.Status == status)
            .Where(c => $"{c.Id} {c.ClientName} {c.ItemName}".Contains(text, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        UpdateButtons();
    }

    private void Filter_Changed(object sender, EventArgs e) => Filter();
    private void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    // Кнопки доступны только для подходящего статуса договора и роли пользователя
    private void UpdateButtons()
    {
        var c = Selected;
        NewButton.IsEnabled = _user.CanCreateContracts;
        RedeemButton.IsEnabled = PartialButton.IsEnabled = ExtendButton.IsEnabled = _user.CanTakeMoney && c is { IsOpen: true };
        AuctionButton.IsEnabled = _user.CanCreateContracts && c?.Status == Contract.Overdue;
        SellButton.IsEnabled = _user.CanTakeMoney && c?.Status == Contract.Auction;
        DetailsText.Text = c == null ? "Выберите договор в таблице, чтобы выполнить операцию." :
            $"{c.TypeName}: {c.ItemName}. {c.ItemDescription}\nОценка {c.Appraisal:N2} руб., ставка {c.Rate}% в день.";
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        var window = new ContractWindow(_user) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) Reload();
    }

    private void Redeem_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } c) return;
        Run(() =>
        {
            if (!Ui.Confirm($"Выкуп по договору № {c.Id}.\n\nДолг: {c.Loan:N2}\nПроценты: {c.Interest:N2}\n" +
                            $"Пени: {c.Penalty:N2}\nИтого к оплате: {c.Total:N2} руб.\n\nПринять оплату?")) return;
            Repository.Redeem(c, _user);
        });
    }

    private void Partial_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } c) return;
        var window = new ValueWindow("Частичный выкуп",
            $"Проценты и пени: {c.Interest + c.Penalty:N2}. Всего: {c.Total:N2}.\nСколько вносит клиент, руб.?", "", "Money")
        { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) Run(() => Repository.PartialRedeem(c, window.Value, _user));
    }

    private void Extend_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } c) return;
        var window = new ValueWindow("Продление договора",
            $"Клиент оплачивает проценты и пени: {c.Interest + c.Penalty:N2} руб.\nНа сколько дней продлить?", "30", "Digits")
        { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) Run(() => Repository.Extend(c, (int)Math.Min(window.Value, 1000), _user));
    }

    private void Auction_Click(object sender, RoutedEventArgs e) => AskPrice("Передача на аукцион", Repository.SendToAuction);

    private void Sell_Click(object sender, RoutedEventArgs e) =>
        AskPrice("Продажа вещи", (c, price) => Repository.Sell(c, price, _user));

    private void AskPrice(string title, Action<Contract, decimal> action)
    {
        if (Selected is not { } c) return;
        var window = new ValueWindow(title, $"{c.ItemName}. Цена продажи, руб.:", c.SalePrice.ToString("0.##"), "Money")
        { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) Run(() => action(c, window.Value));
    }

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception ex) { Ui.Error(ex.Message); }
        Reload();
    }
}
