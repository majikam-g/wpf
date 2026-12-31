using System.Collections.ObjectModel;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت اطلاعات و عملیات پنجره اصلی برنامه
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboardViewModel;
    private readonly BranchesViewModel _branchesViewModel;
    private readonly ContentProducersViewModel _contentProducersViewModel;
    private readonly ProducersViewModel _producersViewModel;

    private NavigationItem? _selectedItem;
    private object? _currentPageViewModel;

    public ObservableCollection<NavigationItem> NavigationItems { get; }
    public RelayCommand NavigateCommand { get; }

    public NavigationItem? SelectedItem
    {
        get => _selectedItem;
        private set => SetProperty(ref _selectedItem, value);
    }

    public object? CurrentPageViewModel
    {
        get => _currentPageViewModel;
        private set => SetProperty(ref _currentPageViewModel, value);
    }

    public string CurrentPageTitle => SelectedItem?.Title ?? "داشبورد";
    public string CurrentPageDescription => SelectedItem?.Description ?? string.Empty;

    public MainWindowViewModel(
        DashboardViewModel dashboardViewModel,
        BranchesViewModel branchesViewModel,
        ContentProducersViewModel contentProducersViewModel,
        ProducersViewModel producersViewModel)
    {
        _dashboardViewModel = dashboardViewModel;
        _branchesViewModel = branchesViewModel;
        _contentProducersViewModel = contentProducersViewModel;
        _producersViewModel = producersViewModel;

        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("داشبورد", "نمای کلی اطلاعات و وضعیت فعالیت‌های برنامه", "⌂"),
            new("مدیریت محتوا", "مدیریت و ثبت اطلاعات محتواها", "▤"),
            new("تولیدات", "مدیریت تولیدات و اطلاعات مرتبط", "▶"),
            new("انتشارها", "مدیریت اطلاعات انتشار محتواها", "◈"),
            new("تهیه‌کنندگان محتوا", "مدیریت ارتباط محتواها با تهیه‌کنندگان", "▣"),
            new("تولیدکنندگان", "مدیریت اطلاعات تولیدکنندگان", "♙"),
            new("موضوعات", "مدیریت موضوعات اصلی و فرعی", "☷"),
            new("شعب", "مدیریت شعب و وضعیت فعالیت آن‌ها", "⌂"),
            new("تنظیمات", "تنظیمات و اطلاعات پایه برنامه", "⚙"),
            new("گزارش‌ها", "مشاهده و تهیه گزارش‌های برنامه", "▥")
        };

        NavigateCommand = new RelayCommand(parameter =>
        {
            if (parameter is NavigationItem item)
                NavigateTo(item);
        });

        NavigateTo(NavigationItems[0]);
    }

    private void NavigateTo(NavigationItem item)
    {
        SelectedItem = item;

        CurrentPageViewModel = item.Title switch
        {
            "داشبورد" => _dashboardViewModel,
            "شعب" => _branchesViewModel,
            "تهیه‌کنندگان محتوا" => _contentProducersViewModel,
            "تولیدکنندگان" => _producersViewModel,
            _ => null
        };

        OnPropertyChanged(nameof(CurrentPageTitle));
        OnPropertyChanged(nameof(CurrentPageDescription));
    }
}