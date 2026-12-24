using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Lombard.Data;
using Lombard.Windows;

namespace Lombard.Views;

public partial class ClientsView : UserControl
{
    private List<Client> _all = [];

    public ClientsView()
    {
        InitializeComponent();
        Reload();
    }

    private void Reload()
    {
        _all = Repository.Clients();
        Filter();
    }

    private void Filter()
    {
        var text = SearchBox.Text.Trim();
        Grid.ItemsSource = _all.Where(c => $"{c.FullName} {c.Passport} {c.Phone}"
            .Contains(text, StringComparison.CurrentCultureIgnoreCase)).ToList();
    }

    private void Search_Changed(object sender, TextChangedEventArgs e) => Filter();

    private void Open(Client client)
    {
        var window = new ClientWindow(client) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) Reload();
    }

    private void Add_Click(object sender, RoutedEventArgs e) => Open(new Client());

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is Client client) Open(client);
        else Ui.Info("Выберите клиента в таблице.");
    }

    private void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Grid.SelectedItem is Client client) Open(client);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not Client client)
        {
            Ui.Info("Выберите клиента в таблице.");
            return;
        }
        if (!Ui.Confirm($"Удалить клиента {client.FullName}?")) return;
        Repository.DeleteClient(client.Id);
        Reload();
    }
}
