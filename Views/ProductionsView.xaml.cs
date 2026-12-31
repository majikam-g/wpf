using System.Windows.Controls;
using ChanelManagement.ViewModels;
using ChanelManagement.Models;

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
            (sender as DataGrid)?.SelectedItem is ProductionListItem item)
        {
            viewModel.EditCommand.Execute(item);
        }
    }
}
