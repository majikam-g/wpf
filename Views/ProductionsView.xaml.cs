using System.Windows.Controls;
using ChanelManagement.ViewModels;

namespace ChanelManagement.Views;

public partial class ProductionsView : UserControl
{
    public ProductionsView()
    {
        InitializeComponent();
    }

    private void ProductionsGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (DataContext is ProductionsViewModel viewModel &&
            (sender as DataGrid)?.SelectedItem is Models.ProductionListItem item)
        {
            viewModel.EditCommand.Execute(item);
        }
    }
}
