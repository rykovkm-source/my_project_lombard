using System.Windows;
using Lombard.Views;

namespace Lombard.Windows;

public partial class MainWindow : Window
{
    private readonly User _user;

    public MainWindow(User user)
    {
        InitializeComponent();
        _user = user;
        UserText.Text = $"{user.Name}\n{user.Role}";
        ReportsButton.Visibility = user.CanSeeReports ? Visibility.Visible : Visibility.Collapsed;
        Page.Content = new HomeView();
    }

    private void Home_Click(object sender, RoutedEventArgs e) => Page.Content = new HomeView();
    private void Clients_Click(object sender, RoutedEventArgs e) => Page.Content = new ClientsView();
    private void Contracts_Click(object sender, RoutedEventArgs e) => Page.Content = new ContractsView(_user);
    private void Items_Click(object sender, RoutedEventArgs e) => Page.Content = new ItemsView();
    private void Reports_Click(object sender, RoutedEventArgs e) => Page.Content = new ReportsView();

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        var login = new LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}
