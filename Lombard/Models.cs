namespace Lombard;

public class User
{
    public string Login { get; init; } = "";
    public string Role { get; init; } = "";
    public string Name { get; init; } = "";

    public const string Admin = "Администратор";
    public const string Appraiser = "Товаровед";
    public const string Cashier = "Кассир";

    public bool CanCreateContracts => Role is Admin or Appraiser;
    public bool CanTakeMoney => Role is Admin or Cashier;
    public bool CanSeeReports => Role is Admin or Cashier;
}

public class Client
{
    public int Id { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string MiddleName { get; set; } = "";
    public string Passport { get; set; } = "";
    public DateTime? BirthDate { get; set; }
    public string Phone { get; set; } = "";
    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}

public record ItemType(int Id, string Name);

public class Contract
{
    public const string Active = "Действует";
    public const string Overdue = "Просрочен";
    public const string Redeemed = "Выкуплен";
    public const string Auction = "На аукционе";
    public const string Sold = "Продан";

    public int Id { get; set; }
    public int ClientId { get; set; }
    public int ItemId { get; set; }
    public string ClientName { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string ItemDescription { get; set; } = "";
    public string TypeName { get; set; } = "";
    public decimal Appraisal { get; set; }       // сумма оценки
    public decimal Loan { get; set; }            // остаток долга (ДеньгиНаРуки)
    public double Rate { get; set; }             // процент в день
    public DateTime IssueDate { get; set; }
    public DateTime AccrualDate { get; set; }    // с какого дня начисляются проценты
    public DateTime DueDate { get; set; }
    public bool Returned { get; set; }
    public bool OnAuction { get; set; }
    public decimal SalePrice { get; set; }       // цена ломбарда
    public DateTime? SaleDate { get; set; }

    public string Status =>
        Returned ? Redeemed :
        SaleDate != null ? Sold :
        OnAuction ? Auction :
        DueDate.Date < DateTime.Today ? Overdue : Active;

    public bool IsOpen => Status is Active or Overdue;
    public decimal Interest => IsOpen ? Calculator.Interest(this, DateTime.Today) : 0;
    public decimal Penalty => IsOpen ? Calculator.Penalty(this, DateTime.Today) : 0;
    public decimal Total => IsOpen ? Loan + Interest + Penalty : 0;
}

public class Operation
{
    public const string Issue = "Выдача";
    public const string Redemption = "Выкуп";
    public const string Partial = "Частичный выкуп";
    public const string Extension = "Продление";
    public const string Sale = "Продажа";

    public DateTime Date { get; set; }
    public int ContractId { get; set; }
    public string Kind { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Principal { get; set; }
    public decimal Interest { get; set; }
    public decimal Penalty { get; set; }
    public string UserLogin { get; set; } = "";
}
