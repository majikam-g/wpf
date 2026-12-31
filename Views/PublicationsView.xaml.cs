using System.Windows.Controls;
using ChanelManagement.Models;
using ChanelManagement.ViewModels;

namespace ChanelManagement.Views;

public partial class PublicationsView : UserControl
{
    public PublicationsView()
    {
        InitializeComponent();
    }

    private void PublicationsGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (DataContext is PublicationsViewModel viewModel &&
            PublicationsGrid.SelectedItem is PublicationListItem item)
        {
            viewModel.EditCommand.Execute(item);
        }
    }
}
