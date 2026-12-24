namespace Lombard;

/// <summary>Расчёт процентов и пеней.</summary>
public static class Calculator
{
    public const double DefaultRate = 0.3;   // % в день за пользование займом
    public const double PenaltyRate = 0.5;   // % в день сверху при просрочке

    public static decimal ForDays(decimal sum, double ratePercent, int days) =>
        Math.Round(sum * (decimal)ratePercent / 100m * days, 2, MidpointRounding.AwayFromZero);

    public static int Days(Contract c, DateTime date)
    {
        int days = (date.Date - c.AccrualDate.Date).Days;
        // за первый день займа проценты берутся, даже если вещь выкупили в тот же день
        if (c.AccrualDate.Date == c.IssueDate.Date) days = Math.Max(days, 1);
        return Math.Max(days, 0);
    }

    public static decimal Interest(Contract c, DateTime date) => ForDays(c.Loan, c.Rate, Days(c, date));

    public static decimal Penalty(Contract c, DateTime date)
    {
        // если после срока уже был платёж, пени считаются от даты этого платежа
        var from = c.AccrualDate > c.DueDate ? c.AccrualDate : c.DueDate;
        return ForDays(c.Loan, PenaltyRate, Math.Max((date.Date - from.Date).Days, 0));
    }
}
