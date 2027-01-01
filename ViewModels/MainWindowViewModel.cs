using System.Collections.ObjectModel;
using ChanelManagement.ViewModels.Base;
using ChanelManagement.Services;
using System.Windows;
using System.IO;
using ChanelManagement.Data;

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
    private readonly UserPreferencesService _preferencesService;
    private bool _isSidebarCollapsed;

    private NavigationItem? _selectedItem;
    private object? _currentPageViewModel;

    public ObservableCollection<NavigationItem> NavigationItems { get; }
    public RelayCommand NavigateCommand { get; }
    public RelayCommand ToggleSidebarCommand { get; }
    public RelayCommand ToggleThemeCommand { get; }
    public bool IsSidebarCollapsed { get => _isSidebarCollapsed; private set { if (SetProperty(ref _isSidebarCollapsed, value)) OnPropertyChanged(nameof(SidebarWidth)); } }
    public GridLength SidebarWidth => IsSidebarCollapsed ? new GridLength(76) : new GridLength(245);
    public bool IsDarkTheme => _preferencesService.IsDarkTheme;
    public string ThemeButtonText => IsDarkTheme ? "☀" : "☾";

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
        TopicsViewModel topicsViewModel,
        ReportsViewModel reportsViewModel,
        UserPreferencesService preferencesService)
    {
        _dashboardViewModel = dashboardViewModel;
        _contentProducersViewModel = contentProducersViewModel;
        _contentsViewModel = contentsViewModel;
        _productionsViewModel = productionsViewModel;
        _publicationsViewModel = publicationsViewModel;
        _producersViewModel = producersViewModel;
        _settingsViewModel = settingsViewModel;
        _topicsViewModel = topicsViewModel;
        _reportsViewModel = reportsViewModel;
        _preferencesService = preferencesService;

        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("داشبورد", "نمای کلی اطلاعات و وضعیت فعالیت‌های برنامه", "⌂", true),
            new("مدیریت محتوا", "مدیریت و ثبت اطلاعات محتواها", "▤"),
            new("تولیدات", "مدیریت تولیدات و اطلاعات مرتبط", "▶"),
            new("انتشارها", "مدیریت اطلاعات انتشار محتواها", "◈", true),
            new("تهیه‌کنندگان محتوا", "مدیریت ارتباط محتواها با تهیه‌کنندگان", "▣"),
            new("تولیدکنندگان", "مدیریت اطلاعات تولیدکنندگان", "♙"),
            new("موضوعات", "مدیریت فهرست یکپارچه موضوعات", "☷", true),
            new("تنظیمات", "تنظیم مسیرها، اطلاعات پایه و پشتیبان‌گیری", "⚙", true),
            new("گزارش‌ها", "مشاهده و تهیه گزارش‌های برنامه", "▥")
        };

        ToggleSidebarCommand = new RelayCommand(_ => IsSidebarCollapsed = !IsSidebarCollapsed);
        ToggleThemeCommand = new RelayCommand(_ => ToggleTheme());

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

    private void ToggleTheme()
    {
        _preferencesService.IsDarkTheme = !_preferencesService.IsDarkTheme;
        _preferencesService.ApplyTheme();
        _preferencesService.Save();
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ThemeButtonText));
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
            "موضوعات" => _topicsViewModel,
            "گزارش‌ها" => _reportsViewModel,
            _ => null
        };

        OnPropertyChanged(nameof(CurrentPageTitle));
        OnPropertyChanged(nameof(CurrentPageDescription));

        // بارگذاری هر صفحه فقط هنگام ورود به آن انجام می‌شود تا شروع برنامه سبک بماند.
        if (!File.Exists(AppDbContext.DatabasePath) ||
            LegacyDatabaseUpgradeService.RequiresInitialSetup(AppDbContext.DatabasePath))
            return;

        switch (item.Title)
        {
            case "داشبورد":
                _dashboardViewModel.RefreshCommand.Execute(null);
                break;
            case "مدیریت محتوا":
                _contentsViewModel.RefreshCommand.Execute(null);
                break;
            case "تولیدات":
                _productionsViewModel.RefreshCommand.Execute(null);
                break;
            case "انتشارها":
                _publicationsViewModel.RefreshCommand.Execute(null);
                break;
            case "تهیه‌کنندگان محتوا":
                _contentProducersViewModel.RefreshCommand.Execute(null);
                break;
            case "تولیدکنندگان":
                _producersViewModel.RefreshCommand.Execute(null);
                break;
            case "موضوعات":
                _topicsViewModel.RefreshCommand.Execute(null);
                break;
            case "گزارش‌ها":
                _reportsViewModel.RefreshCommand.Execute(null);
                break;
        }
    }
}