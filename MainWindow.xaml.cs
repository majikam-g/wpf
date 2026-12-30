using System.Windows;
using ChanelManagement.ViewModels;

namespace ChanelManagement;

/// <summary>
/// پنجره اصلی برنامه
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();

        // اتصال ViewModel به رابط کاربری
        DataContext = viewModel;
    }
}