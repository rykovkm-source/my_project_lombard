using System.Windows.Controls;
using Lombard.Data;

namespace Lombard.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
        TitleText.Text = $"Сводка за {DateTime.Today:dd.MM.yyyy}";

        var contracts = Repository.Contracts();
        var today = Repository.Operations(DateTime.Today, DateTime.Today);

        ActiveText.Text = contracts.Count(c => c.Status == Contract.Active).ToString();
        OverdueText.Text = contracts.Count(c => c.Status == Contract.Overdue).ToString();
        IssuedText.Text = today.Where(o => o.Kind == Operation.Issue).Sum(o => o.Amount).ToString("N2");
        IncomeText.Text = today.Where(o => o.Kind != Operation.Issue).Sum(o => o.Amount).ToString("N2");
        Grid.ItemsSource = contracts.Where(c => c.IsOpen && c.DueDate <= DateTime.Today.AddDays(3))
            .OrderBy(c => c.DueDate).ToList();
    }
}
