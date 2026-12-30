using System.Windows;
using System.Windows.Controls;
using ChanelManagement.ViewModels;

namespace ChanelManagement.Views;

/// <summary>
/// رابط کاربری صفحه داشبورد
/// </summary>
public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();

        // بارگذاری اطلاعات هنگام نمایش صفحه
        Loaded += DashboardView_Loaded;
    }

    /// <summary>
    /// دریافت اطلاعات داشبورد پس از بارگذاری کنترل
    /// </summary>
    private async void DashboardView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is DashboardViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}