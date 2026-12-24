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

    // ---------- договоры и имущество ----------

    public static List<ItemType> ItemTypes() =>
        Db.Query("SELECT * FROM [Типы товара] ORDER BY [Код типа]").Rows.Cast<DataRow>()
            .Select(r => new ItemType(Int(r, "Код типа"), Str(r, "Тип товара"))).ToList();

    public static List<Contract> Contracts()
    {
        var clients = Clients().ToDictionary(c => c.Id, c => c.FullName);
        var types = ItemTypes().ToDictionary(t => t.Id, t => t.Name);
        var items = Db.Query("SELECT * FROM [Товар]").Rows.Cast<DataRow>().ToDictionary(r => Int(r, "КодТовара"));

        return Db.Query("SELECT * FROM [Договор] ORDER BY [КодДоговора] DESC").Rows.Cast<DataRow>().Select(r =>
        {
            var itemId = Int(r, "КодТовара");
            items.TryGetValue(itemId, out var item);
            return new Contract
            {
                Id = Int(r, "КодДоговора"),
                ClientId = Int(r, "КодКлиента"),
                ItemId = itemId,
                ClientName = clients.GetValueOrDefault(Int(r, "КодКлиента"), ""),
                ItemName = item == null ? "" : Str(item, "Название"),
                ItemDescription = item == null ? "" : Str(item, "Описание"),
                TypeName = item == null ? "" : types.GetValueOrDefault(Int(item, "Тип товара"), ""),
                Appraisal = Money(r, "СуммаОценки"),
                Loan = Money(r, "ДеньгиНаРуки"),
                Rate = Convert.ToDouble(r["Ставка"]),
                IssueDate = Date(r, "ДатаВыдачи") ?? DateTime.Today,
                AccrualDate = Date(r, "ДатаРасчета") ?? DateTime.Today,
                DueDate = Date(r, "ДатаВозвратаДенег") ?? DateTime.Today,
                Returned = r["Возврат"] is true,
                OnAuction = r["НаАукционе"] is true,
                SalePrice = Money(r, "Цена ломбарда"),
                SaleDate = Date(r, "Дата продажи")
            };
        }).ToList();
    }

    public static int CreateContract(int clientId, string itemName, string description, int typeId,
        decimal appraisal, decimal loan, double rate, DateTime dueDate, User user)
    {
        int contractId = 0;
        var today = DateTime.Today;
        Db.Transaction(tx =>
        {
            int itemId = tx.NextId("Товар", "КодТовара");
            tx.Execute("INSERT INTO [Товар] ([КодТовара], [Название], [Тип товара], [Описание]) VALUES (?, ?, ?, ?)",
                itemId, itemName, typeId, description);

            contractId = tx.NextId("Договор", "КодДоговора");
            tx.Execute("INSERT INTO [Договор] ([КодДоговора], [КодТовара], [КодКлиента], [ДеньгиНаРуки], [ДатаВозвратаДенег], " +
                       "[Возврат], [Цена ломбарда], [СуммаОценки], [Ставка], [ДатаВыдачи], [ДатаРасчета], [НаАукционе]) " +
                       "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
                contractId, itemId, clientId, loan, dueDate, false, appraisal, appraisal, rate, today, today, false);

            Log(tx, contractId, Operation.Issue, loan, loan, 0, 0, user);
        });
        return contractId;
    }

    // ---------- операции по договору ----------

    public static void Redeem(Contract c, User user) => Db.Transaction(tx =>
    {
        RequireOpen(c);
        Update(tx, "UPDATE [Договор] SET [Возврат] = ? WHERE [КодДоговора] = ? AND [Возврат] = False", true, c.Id);
        Log(tx, c.Id, Operation.Redemption, c.Total, c.Loan, c.Interest, c.Penalty, user);
    });

    /// <summary>Частичный выкуп: сначала гасятся пени и проценты, остаток уменьшает долг.</summary>
    public static void PartialRedeem(Contract c, decimal amount, User user) => Db.Transaction(tx =>
    {
        RequireOpen(c);
        decimal charges = c.Interest + c.Penalty;
        if (amount <= charges || amount >= c.Total)
            throw new InvalidOperationException($"Сумма должна быть больше {charges:N2} и меньше {c.Total:N2} руб.");
        decimal principal = amount - charges;
        Update(tx, "UPDATE [Договор] SET [ДеньгиНаРуки] = ?, [ДатаРасчета] = ? WHERE [КодДоговора] = ?",
            c.Loan - principal, PaidUntil(c), c.Id);
        Log(tx, c.Id, Operation.Partial, amount, principal, c.Interest, c.Penalty, user);
    });

    /// <summary>Продление: клиент платит проценты и пени, срок переносится.</summary>
    public static void Extend(Contract c, int days, User user) => Db.Transaction(tx =>
    {
        RequireOpen(c);
        if (days < 1 || days > 365) throw new InvalidOperationException("Продлить можно на срок от 1 до 365 дней.");
        var start = c.DueDate > DateTime.Today ? c.DueDate : DateTime.Today;
        Update(tx, "UPDATE [Договор] SET [ДатаВозвратаДенег] = ?, [ДатаРасчета] = ? WHERE [КодДоговора] = ?",
            start.AddDays(days), PaidUntil(c), c.Id);
        Log(tx, c.Id, Operation.Extension, c.Interest + c.Penalty, 0, c.Interest, c.Penalty, user);
    });

    public static void SendToAuction(Contract c, decimal price)
    {
        if (c.Status != Contract.Overdue)
            throw new InvalidOperationException("На аукцион передаётся только просроченное имущество.");
        Db.Execute("UPDATE [Договор] SET [НаАукционе] = ?, [Цена ломбарда] = ? WHERE [КодДоговора] = ?", true, price, c.Id);
    }

    public static void Sell(Contract c, decimal price, User user) => Db.Transaction(tx =>
    {
        if (c.Status != Contract.Auction)
            throw new InvalidOperationException("Продать можно только вещь, переданную на аукцион.");
        Update(tx, "UPDATE [Договор] SET [Дата продажи] = ?, [Цена ломбарда] = ? WHERE [КодДоговора] = ? AND [Дата продажи] IS NULL",
            DateTime.Today, price, c.Id);
        Log(tx, c.Id, Operation.Sale, price, 0, 0, 0, user);
    });

    public static List<Operation> Operations(DateTime from, DateTime to) =>
        Db.Query("SELECT * FROM [Операции] WHERE [ДатаОперации] >= ? AND [ДатаОперации] < ? ORDER BY [ДатаОперации], [КодОперации]",
            from.Date, to.Date.AddDays(1)).Rows.Cast<DataRow>().Select(r => new Operation
            {
                Date = Date(r, "ДатаОперации") ?? DateTime.Today,
                ContractId = Int(r, "КодДоговора"),
                Kind = Str(r, "Вид"),
                Amount = Money(r, "Сумма"),
                Principal = Money(r, "ОсновнойДолг"),
                Interest = Money(r, "Проценты"),
                Penalty = Money(r, "Пеня"),
                UserLogin = Str(r, "Логин")
            }).ToList();

    // До какой даты проценты уже оплачены. Обычно это сегодня, а при оплате в день выдачи - завтра,
    // потому что за первый день проценты уже взяты.
    private static DateTime PaidUntil(Contract c) => c.AccrualDate.AddDays(Calculator.Days(c, DateTime.Today));

    private static void RequireOpen(Contract c)
    {
        if (!c.IsOpen) throw new InvalidOperationException($"Операция невозможна: договор в статусе «{c.Status}».");
    }

    private static void Update(Db.Tx tx, string sql, params object?[] args)
    {
        if (tx.Execute(sql, args) != 1)
            throw new InvalidOperationException("Договор уже изменён. Обновите список и повторите.");
    }

    private static void Log(Db.Tx tx, int contractId, string kind, decimal amount, decimal principal,
        decimal interest, decimal penalty, User user) =>
        tx.Execute("INSERT INTO [Операции] ([ДатаОперации], [КодДоговора], [Вид], [Сумма], [ОсновнойДолг], [Проценты], [Пеня], [Логин]) " +
                   "VALUES (?, ?, ?, ?, ?, ?, ?, ?)",
            DateTime.Today, contractId, kind, amount, principal, interest, penalty, user.Login);

    private static string Str(DataRow r, string column) => r[column] is DBNull ? "" : r[column].ToString()!;
    private static int Int(DataRow r, string column) => r[column] is DBNull ? 0 : Convert.ToInt32(r[column]);
    private static decimal Money(DataRow r, string column) => r[column] is DBNull ? 0 : Convert.ToDecimal(r[column]);
    private static DateTime? Date(DataRow r, string column) => r[column] is DBNull ? null : Convert.ToDateTime(r[column]);
}
