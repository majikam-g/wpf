using System.Collections.ObjectModel;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت ناوبری پنجره اصلی برنامه
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboardViewModel;
    private readonly ContentProducersViewModel _contentProducersViewModel;
    private readonly ContentsViewModel _contentsViewModel;
    private readonly ProductionsViewModel _productionsViewModel;
    private readonly PublicationsViewModel _publicationsViewModel;
    private readonly ProducersViewModel _producersViewModel;
    private readonly SettingsViewModel _settingsViewModel;
    private readonly TopicsViewModel _topicsViewModel;
    private readonly ReportsViewModel _reportsViewModel;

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
        ContentProducersViewModel contentProducersViewModel,
        ContentsViewModel contentsViewModel,
        ProductionsViewModel productionsViewModel,
        PublicationsViewModel publicationsViewModel,
        ProducersViewModel producersViewModel,
        SettingsViewModel settingsViewModel,
        TopicsViewModel topicsViewModel,\n        ReportsViewModel reportsViewModel)
    {
        _dashboardViewModel = dashboardViewModel;
        _contentProducersViewModel = contentProducersViewModel;
        _contentsViewModel = contentsViewModel;
        _productionsViewModel = productionsViewModel;
        _publicationsViewModel = publicationsViewModel;
        _producersViewModel = producersViewModel;
        _settingsViewModel = settingsViewModel;
        _topicsViewModel = topicsViewModel;\n        _reportsViewModel = reportsViewModel;

        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("داشبورد", "نمای کلی اطلاعات و وضعیت فعالیت‌های برنامه", "⌂"),
            new("مدیریت محتوا", "مدیریت و ثبت اطلاعات محتواها", "▤"),
            new("تولیدات", "مدیریت تولیدات و اطلاعات مرتبط", "▶"),
            new("انتشارها", "مدیریت اطلاعات انتشار محتواها", "◈"),
            new("تهیه‌کنندگان محتوا", "مدیریت ارتباط محتواها با تهیه‌کنندگان", "▣"),
            new("تولیدکنندگان", "مدیریت اطلاعات تولیدکنندگان", "♙"),
            new("موضوعات", "مدیریت فهرست یکپارچه موضوعات", "☷"),
            new("تنظیمات", "تنظیم مسیرها، اطلاعات پایه و پشتیبان‌گیری", "⚙"),
            new("گزارش‌ها", "مشاهده و تهیه گزارش‌های برنامه", "▥")
        };

        NavigateCommand = new RelayCommand(parameter =>
        {
            if (parameter is NavigationItem item)
                NavigateTo(item);
        });

        NavigateTo(NavigationItems[0]);
    }


    public void ShowInitialSetup()
    {
        _settingsViewModel.SetInitialSetupMode();
        // تا پیش از انتقال دیتابیس، فقط تنظیمات و ابزار انتقال در دسترس باشد.
        var settingsItem = NavigationItems.First(x => x.Title == "تنظیمات");
        for (int i = NavigationItems.Count - 1; i >= 0; i--)
        {
            if (!ReferenceEquals(NavigationItems[i], settingsItem))
                NavigationItems.RemoveAt(i);
        }

        NavigateTo(settingsItem);
    }

    private void NavigateTo(NavigationItem item)
    {
        SelectedItem = item;

        if (item.Title == "تنظیمات")
            _settingsViewModel.ShowHome();

        CurrentPageViewModel = item.Title switch
        {
            "داشبورد" => _dashboardViewModel,
            "مدیریت محتوا" => _contentsViewModel,
            "تولیدات" => _productionsViewModel,
            "انتشارها" => _publicationsViewModel,
            "تهیه‌کنندگان محتوا" => _contentProducersViewModel,
            "تولیدکنندگان" => _producersViewModel,
            "تنظیمات" => _settingsViewModel,
            "موضوعات" => _topicsViewModel,\n            "گزارش‌ها" => _reportsViewModel,
            _ => null
        };

        OnPropertyChanged(nameof(CurrentPageTitle));
        OnPropertyChanged(nameof(CurrentPageDescription));
    }
}