using System.Windows.Controls;
using Lombard.Data;

namespace Lombard.Views;

public partial class ItemsView : UserControl
{
    private const string AllTypes = "Все категории";
    private readonly List<Contract> _all;

    public ItemsView()
    {
        InitializeComponent();
        _all = Repository.Contracts(); // у каждой вещи есть свой договор, статус берётся из него
        TypeBox.ItemsSource = new[] { AllTypes }.Concat(Repository.ItemTypes().Select(t => t.Name)).ToList();
        TypeBox.SelectedIndex = 0;
        Filter();
    }

    private void Filter_Changed(object sender, EventArgs e) => Filter();

    private void Filter()
    {
        if (TypeBox.SelectedItem is not string type) return;
        var list = _all
            .Where(c => type == AllTypes || c.TypeName == type)
            .Where(c => StoredBox.IsChecked != true || c.Status is not (Contract.Redeemed or Contract.Sold))
            .OrderBy(c => c.ItemId).ToList();
        Grid.ItemsSource = list;
        SummaryText.Text = $"Вещей: {list.Count}, общая сумма оценки: {list.Sum(c => c.Appraisal):N2} руб.";
    }
}
