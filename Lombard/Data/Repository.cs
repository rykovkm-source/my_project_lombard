using System.Data;

namespace Lombard.Data;

/// <summary>Все SQL-запросы программы.</summary>
public static class Repository
{
    public static User? Login(string login, string password, string role)
    {
        var rows = Db.Query("SELECT * FROM [Пользователи] WHERE [Логин] = ? AND [ХешПароля] = ? AND [Роль] = ?",
            login, Schema.Hash(login, password), role).Rows;
        return rows.Count == 0 ? null : new User { Login = login, Role = role, Name = Str(rows[0], "ФИО") };
    }

    // ---------- клиенты ----------

    public static List<Client> Clients() =>
        Db.Query("SELECT * FROM [Клиенты] ORDER BY [Фамилия], [Имя]").Rows.Cast<DataRow>().Select(r => new Client
        {
            Id = Int(r, "КодКлиента"),
            LastName = Str(r, "Фамилия"),
            FirstName = Str(r, "Имя"),
            MiddleName = Str(r, "Отчество"),
            Passport = Str(r, "Серия-Номер Паспорта"),
            BirthDate = Date(r, "ДатаРождения"),
            Phone = Str(r, "Телефон")
        }).ToList();

    public static void SaveClient(Client c) => Db.Transaction(tx =>
    {
        object?[] values = [c.LastName, c.FirstName, c.MiddleName, c.Passport, c.BirthDate, c.Phone];
        if (c.Id == 0)
        {
            c.Id = tx.NextId("Клиенты", "КодКлиента");
            tx.Execute("INSERT INTO [Клиенты] ([Фамилия], [Имя], [Отчество], [Серия-Номер Паспорта], [ДатаРождения], [Телефон], [КодКлиента]) " +
                       "VALUES (?, ?, ?, ?, ?, ?, ?)", [.. values, c.Id]);
        }
        else
            tx.Execute("UPDATE [Клиенты] SET [Фамилия] = ?, [Имя] = ?, [Отчество] = ?, [Серия-Номер Паспорта] = ?, " +
                       "[ДатаРождения] = ?, [Телефон] = ? WHERE [КодКлиента] = ?", [.. values, c.Id]);
    });

    public static void DeleteClient(int id)
    {
        if (Db.Query("SELECT [КодДоговора] FROM [Договор] WHERE [КодКлиента] = ?", id).Rows.Count > 0)
            throw new InvalidOperationException("Нельзя удалить клиента, у которого есть договоры.");
        Db.Execute("DELETE FROM [Клиенты] WHERE [КодКлиента] = ?", id);
    }

    private static string Str(DataRow r, string column) => r[column] is DBNull ? "" : r[column].ToString()!;
    private static int Int(DataRow r, string column) => r[column] is DBNull ? 0 : Convert.ToInt32(r[column]);
    private static decimal Money(DataRow r, string column) => r[column] is DBNull ? 0 : Convert.ToDecimal(r[column]);
    private static DateTime? Date(DataRow r, string column) => r[column] is DBNull ? null : Convert.ToDateTime(r[column]);
}
