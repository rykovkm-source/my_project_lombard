using System.Data.OleDb;
using System.Security.Cryptography;
using System.Text;

namespace Lombard.Data;

/// <summary>
/// Добавляет в базу то, чего не было в первой версии на Access: пользователей, журнал операций
/// и новые поля. Уже существующие данные не удаляются.
/// </summary>
public static class Schema
{
    public static void Upgrade()
    {
        AddColumn("Товар", "Описание", "TEXT(255)");
        AddColumn("Договор", "СуммаОценки", "CURRENCY");
        AddColumn("Договор", "Ставка", "DOUBLE");
        AddColumn("Договор", "ДатаВыдачи", "DATETIME");
        AddColumn("Договор", "ДатаРасчета", "DATETIME");
        AddColumn("Договор", "НаАукционе", "YESNO");

        // старые договоры: считаем, что заём выдавали на 30 дней
        Db.Execute("UPDATE [Договор] SET [ДатаВыдачи] = DateAdd('d', -30, [ДатаВозвратаДенег]) WHERE [ДатаВыдачи] IS NULL");
        Db.Execute("UPDATE [Договор] SET [ДатаРасчета] = [ДатаВыдачи] WHERE [ДатаРасчета] IS NULL");
        Db.Execute("UPDATE [Договор] SET [СуммаОценки] = [ДеньгиНаРуки] WHERE [СуммаОценки] IS NULL");
        Db.Execute("UPDATE [Договор] SET [Ставка] = ? WHERE [Ставка] IS NULL", Calculator.DefaultRate);

        if (!TableExists("Операции"))
            Db.Execute("CREATE TABLE [Операции] ([КодОперации] AUTOINCREMENT PRIMARY KEY, [ДатаОперации] DATETIME, " +
                       "[КодДоговора] LONG, [Вид] TEXT(30), [Сумма] CURRENCY, [ОсновнойДолг] CURRENCY, " +
                       "[Проценты] CURRENCY, [Пеня] CURRENCY, [Логин] TEXT(30))");

        if (!TableExists("Пользователи"))
        {
            Db.Execute("CREATE TABLE [Пользователи] ([Логин] TEXT(30) PRIMARY KEY, [ХешПароля] TEXT(64), [Роль] TEXT(30), [ФИО] TEXT(100))");
            // учебные учётные записи, пароли перечислены в README.md
            AddUser("admin", "admin123", User.Admin, "Администратор системы");
            AddUser("tovaroved", "tovar123", User.Appraiser, "Дежурный товаровед");
            AddUser("kassir", "kassa123", User.Cashier, "Дежурный кассир");
        }
    }

    public static string Hash(string login, string password) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(login.ToLowerInvariant() + ":" + password)));

    private static void AddUser(string login, string password, string role, string name) =>
        Db.Execute("INSERT INTO [Пользователи] ([Логин], [ХешПароля], [Роль], [ФИО]) VALUES (?, ?, ?, ?)",
            login, Hash(login, password), role, name);

    private static bool TableExists(string table)
    {
        using var connection = Db.Open();
        return connection.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, [null, null, table, null])!.Rows.Count > 0;
    }

    private static void AddColumn(string table, string column, string type)
    {
        bool exists;
        using (var connection = Db.Open())
            exists = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, [null, null, table, column])!.Rows.Count > 0;
        if (!exists)
            Db.Execute($"ALTER TABLE [{table}] ADD COLUMN [{column}] {type}");
    }
}
