using System.Collections.ObjectModel;
using ChanelManagement.Models.Dashboard;
using ChanelManagement.Services;
using ChanelManagement.ViewModels.Base;

namespace ChanelManagement.ViewModels;

/// <summary>
/// مدیریت اطلاعات و عملیات صفحه داشبورد
/// </summary>
public sealed class DashboardViewModel : ObservableObject
{
    private readonly DashboardService _dashboardService;

    private bool _isLoading;
    private string? _errorMessage;

    private DashboardStatistics _statistics = new();

    public DashboardStatistics Statistics
    {
        get => _statistics;
        private set => SetProperty(ref _statistics, value);
    }

    public ObservableCollection<RecentActivityItem> RecentActivities { get; }
        = new();

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
                RefreshCommand.RaiseCanExecuteChanged();
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public RelayCommand RefreshCommand { get; }

    public DashboardViewModel(DashboardService dashboardService)
    {
        _dashboardService = dashboardService;

        // ایجاد دستور بروزرسانی اطلاعات
        RefreshCommand = new RelayCommand(
            async _ => await LoadAsync(),
            _ => !IsLoading);
    }

    /// <summary>
    /// دریافت آمار و فعالیت‌های اخیر داشبورد
    /// </summary>
    public async Task LoadAsync()
    {
        if (IsLoading)
            return;

        try
        {
            IsLoading = true;
            ErrorMessage = null;

            // دریافت آمار کلی
            Statistics = await _dashboardService.GetStatisticsAsync();

            // دریافت فعالیت‌های اخیر
            var activities =
                await _dashboardService.GetRecentActivitiesAsync();

            // جایگزینی اطلاعات قبلی
            RecentActivities.Clear();

            foreach (var activity in activities)
                RecentActivities.Add(activity);
        }
        catch (Exception ex)
        {
            // نگهداری پیام خطا برای نمایش در رابط کاربری
            ErrorMessage = $"خطا در دریافت اطلاعات داشبورد: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}