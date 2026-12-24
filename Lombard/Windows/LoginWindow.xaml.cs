using System.Windows;
using Lombard.Data;

namespace Lombard.Windows;

public partial class LoginWindow : Window
{
    private bool _schemaReady;

    public LoginWindow()
    {
        InitializeComponent();
        RoleBox.ItemsSource = new[] { User.Admin, User.Appraiser, User.Cashier };
        LoginBox.Focus();
    }

    private void Enter_Click(object sender, RoutedEventArgs e)
    {
        var login = LoginBox.Text.Trim().ToLowerInvariant();
        if (login.Length == 0 || PasswordBox.Password.Length == 0)
        {
            Ui.Error("Введите логин и пароль.");
            return;
        }
        try
        {
            if (!_schemaReady)
            {
                Schema.Upgrade();
                _schemaReady = true;
            }
            var user = Repository.Login(login, PasswordBox.Password, (string)RoleBox.SelectedItem);
            if (user == null)
            {
                Ui.Error("Неверный логин, пароль или роль.");
                return;
            }
            var main = new MainWindow(user);
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }
        catch (Exception ex)
        {
            Ui.Error(ex.Message);
        }
    }
}
