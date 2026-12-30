using System.Collections.ObjectModel;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت اطلاعات و عملیات پنجره اصلی برنامه
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboardViewModel;

    private NavigationItem? _selectedItem;
    private object? _currentPageViewModel;

    public ObservableCollection<NavigationItem> NavigationItems { get; }

    public RelayCommand NavigateCommand { get; }

    /// <summary>
    /// گزینه انتخاب‌شده در منوی کناری
    /// </summary>
    public NavigationItem? SelectedItem
    {
        get => _selectedItem;
        private set => SetProperty(ref _selectedItem, value);
    }

    /// <summary>
    /// ViewModel صفحه جاری
    /// </summary>
    public object? CurrentPageViewModel
    {
        get => _currentPageViewModel;
        private set => SetProperty(ref _currentPageViewModel, value);
    }

    public string CurrentPageTitle =>
        SelectedItem?.Title ?? "داشبورد";

    public string CurrentPageDescription =>
        SelectedItem?.Description ?? string.Empty;

    public MainWindowViewModel(DashboardViewModel dashboardViewModel)
    {
        _dashboardViewModel = dashboardViewModel;

        // تعریف گزینه‌های منوی اصلی برنامه
        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("داشبورد", "نمای کلی اطلاعات و وضعیت فعالیت‌های برنامه", "⌂"),
            new("مدیریت محتوا", "مدیریت و ثبت اطلاعات محتواها", "▤"),
            new("تولیدات", "مدیریت تولیدات و اطلاعات مرتبط", "▶"),
            new("انتشارها", "مدیریت اطلاعات انتشار محتواها", "◈"),
            new("تهیه‌کنندگان محتوا", "مدیریت ارتباط محتواها با تهیه‌کنندگان", "▣"),
            new("تولیدکنندگان", "مدیریت اطلاعات تولیدکنندگان", "♙"),
            new("موضوعات", "مدیریت موضوعات اصلی و فرعی", "☷"),
            new("تنظیمات", "تنظیمات و اطلاعات پایه برنامه", "⚙"),
            new("گزارش‌ها", "مشاهده و تهیه گزارش‌های برنامه", "▥")
        };

        // ایجاد دستور تغییر صفحه
        NavigateCommand = new RelayCommand(parameter =>
        {
            if (parameter is NavigationItem item)
                NavigateTo(item);
        });

        // نمایش داشبورد هنگام شروع برنامه
        NavigateTo(NavigationItems[0]);
    }

    /// <summary>
    /// انتخاب صفحه جدید از طریق منوی کناری
    /// </summary>
    private void NavigateTo(NavigationItem item)
    {
        SelectedItem = item;

        // انتخاب ViewModel متناسب با صفحه
        CurrentPageViewModel = item.Title == "داشبورد"
            ? _dashboardViewModel
            : null;

        OnPropertyChanged(nameof(CurrentPageTitle));
        OnPropertyChanged(nameof(CurrentPageDescription));
    }
}