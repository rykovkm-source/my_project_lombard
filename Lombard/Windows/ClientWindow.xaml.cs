using System.Text.RegularExpressions;
using System.Windows;
using Lombard.Data;

namespace Lombard.Windows;

public partial class ClientWindow : Window
{
    private readonly Client _client;

    public ClientWindow(Client client)
    {
        InitializeComponent();
        PassportBox.PreviewTextInput += Input.Digits;
        _client = client;
        LastBox.Text = client.LastName;
        FirstBox.Text = client.FirstName;
        MiddleBox.Text = client.MiddleName;
        PassportBox.Text = client.Passport;
        BirthPicker.SelectedDate = client.BirthDate;
        PhoneBox.Text = client.Phone;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        const string name = @"^[\p{L}][\p{L} \-]*$";
        var last = LastBox.Text.Trim();
        var first = FirstBox.Text.Trim();
        var middle = MiddleBox.Text.Trim();
        var phone = PhoneBox.Text.Trim();

        var errors = new List<string>();
        if (!Regex.IsMatch(last, name)) errors.Add("Фамилия: только буквы.");
        if (!Regex.IsMatch(first, name)) errors.Add("Имя: только буквы.");
        if (middle.Length > 0 && !Regex.IsMatch(middle, name)) errors.Add("Отчество: только буквы.");
        if (!Regex.IsMatch(PassportBox.Text, @"^\d{10}$")) errors.Add("Паспорт: ровно 10 цифр.");
        if (BirthPicker.SelectedDate is not { } birth) errors.Add("Укажите дату рождения.");
        else if (birth > DateTime.Today.AddYears(-18) || birth < DateTime.Today.AddYears(-110))
            errors.Add("Клиенту должно быть не меньше 18 лет.");
        if (!Regex.IsMatch(phone, @"^\+?[\d\-() ]{5,18}$")) errors.Add("Телефон: цифры, пробелы, скобки и дефисы.");

        if (errors.Count > 0)
        {
            Ui.Error(string.Join("\n", errors));
            return;
        }

        _client.LastName = last;
        _client.FirstName = first;
        _client.MiddleName = middle;
        _client.Passport = PassportBox.Text;
        _client.BirthDate = BirthPicker.SelectedDate;
        _client.Phone = phone;
        Repository.SaveClient(_client);
        DialogResult = true;
    }
}
