using System.Windows.Controls;
using System.Windows.Input;

namespace ChanelManagement.Views;

public partial class ContentsView : UserControl
{
    public ContentsView()
    {
        InitializeComponent();
    }

    private void ContentsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not ChanelManagement.ViewModels.ContentsViewModel viewModel)
            return;

        if (viewModel.SelectedContent is not null)
            viewModel.EditCommand.Execute(viewModel.SelectedContent);
    }
}