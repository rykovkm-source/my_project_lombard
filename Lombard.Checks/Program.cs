using System.IO;
using Lombard;
using Lombard.Data;

// Контрольная программа: проверяет слой данных и расчёты на КОПИИ базы.
// Запуск: dotnet run --project Lombard.Checks   (код возврата 0, если всё прошло)
internal static class Program
{
    private static int _failed, _total;
    private static readonly DateTime Today = DateTime.Today;

    private static int Main()
    {
        var copy = Path.Combine(Path.GetTempPath(), "lombard_checks.accdb");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Lombard.accdb"), copy, true);
        Db.FilePath = copy;
        try
        {
            Run();
        }
        finally
        {
            File.Delete(copy);
        }
        Console.WriteLine($"\nПроверок: {_total}, не прошло: {_failed}");
        return _failed;
    }

    private static void Check(string name, bool ok)
    {
        _total++;
        if (!ok) _failed++;
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}");
    }

    private static bool Refused(Action action)
    {
        try { action(); return false; }
        catch (InvalidOperationException) { return true; }
    }

    private static Contract Get(int id) => Repository.Contracts().Single(c => c.Id == id);

    private static void Run()
    {
        Schema.Upgrade();
        Schema.Upgrade(); // повторный запуск ничего не ломает

        // 1. вход
        var admin = Repository.Login("admin", "admin123", User.Admin);
        Check("1. верный логин, пароль и роль", admin != null);
        Check("1. неверный пароль отклонён", Repository.Login("admin", "x", User.Admin) == null);
        Check("1. чужая роль отклонена", Repository.Login("admin", "admin123", User.Cashier) == null);
        Check("1. SQL-инъекция в пароле не проходит", Repository.Login("admin", "' OR '1'='1", User.Admin) == null);

        // 2. клиенты
        var client = new Client { LastName = "Тестов", FirstName = "Тест", Passport = "1111222233", BirthDate = new DateTime(1990, 1, 1), Phone = "123-45-67" };
        Repository.SaveClient(client);
        client.Phone = "765-43-21";
        Repository.SaveClient(client);
        Check("2. клиент добавлен и изменён", Repository.Clients().Single(c => c.Id == client.Id).Phone == "765-43-21");

        // 3. оформление договора
        int id = Repository.CreateContract(client.Id, "Кольцо", "золото 585", 1, 12000.50m, 10000m, 0.3, Today.AddDays(30), admin!);
        var c1 = Get(id);
        Check("3. договор создан: статус, проценты за день, описание",
            c1.Status == Contract.Active && c1.Interest == 30m && c1.Penalty == 0 && c1.Appraisal == 12000.50m && c1.ItemDescription == "золото 585");
        Check("3. клиента с договором удалить нельзя", Refused(() => Repository.DeleteClient(client.Id)));

        // 4. частичный выкуп и первый день
        Check("4. взнос меньше процентов отклонён", Refused(() => Repository.PartialRedeem(c1, 30m, admin!)));
        Check("4. взнос на всю сумму отклонён", Refused(() => Repository.PartialRedeem(c1, c1.Total, admin!)));
        Repository.PartialRedeem(c1, 4030m, admin!);
        c1 = Get(id);
        Check("4. частичный выкуп: долг 6 000, проценты 0", c1.Loan == 6000m && c1.Interest == 0 && c1.Total == 6000m);
        Check("4. первый день не оплачивается дважды", Calculator.Interest(c1, Today.AddDays(1)) == 0 && Calculator.Interest(c1, Today.AddDays(2)) == 18m);

        // 5. продление
        Repository.Extend(c1, 10, admin!);
        c1 = Get(id);
        Check("5. продление на 10 дней: срок + 40 дней", c1.DueDate == Today.AddDays(40));
        Check("5. не просроченный договор на аукцион не уходит", Refused(() => Repository.SendToAuction(c1, 100)));

        // 6. выкуп
        Repository.Redeem(c1, admin!);
        c1 = Get(id);
        Check("6. выкуп: статус «Выкуплен», к оплате 0", c1.Status == Contract.Redeemed && c1.Total == 0);
        Check("6. повторный выкуп отклонён", Refused(() => Repository.Redeem(c1, admin!)));

        // 7. просрочка: договор на 2 500 ₽, выдан 36 дней назад, срок вышел 6 дней назад
        int overdueId = Repository.CreateContract(client.Id, "Часы", "", 1, 3000m, 2500m, 0.3, Today.AddDays(30), admin!);
        Db.Execute("UPDATE [Договор] SET [ДатаВыдачи] = ?, [ДатаРасчета] = ?, [ДатаВозвратаДенег] = ? WHERE [КодДоговора] = ?",
            Today.AddDays(-36), Today.AddDays(-36), Today.AddDays(-6), overdueId);
        var c2 = Get(overdueId);
        Check("7. просрочка 6 дней: проценты 270, пени 75", c2.Status == Contract.Overdue && c2.Interest == 270m && c2.Penalty == 75m);

        // 8. аукцион и продажа
        Repository.SendToAuction(c2, 5500m);
        c2 = Get(overdueId);
        Check("8. передача на аукцион с ценой 5 500", c2.Status == Contract.Auction && c2.SalePrice == 5500m);
        Repository.Sell(c2, 5200m, admin!);
        Check("8. продажа: статус «Продан»", Get(overdueId).Status == Contract.Sold);

        // 9. журнал операций
        var kinds = Repository.Operations(Today, Today).Select(o => o.Kind).OrderBy(k => k).ToList();
        string[] expected = [Operation.Issue, Operation.Issue, Operation.Partial, Operation.Extension, Operation.Redemption, Operation.Sale];
        Check("9. в журнале за сегодня 6 операций", kinds.SequenceEqual(expected.OrderBy(k => k)));

        // 10. удаление клиента без договоров
        var spare = new Client { LastName = "Пустой", FirstName = "Клиент", Passport = "0000000000", BirthDate = new DateTime(1990, 1, 1), Phone = "11111" };
        Repository.SaveClient(spare);
        Repository.DeleteClient(spare.Id);
        Check("2. клиент без договоров удалён", Repository.Clients().All(c => c.Id != spare.Id));
    }
}
