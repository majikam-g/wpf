using System.Globalization;

namespace ChanelManagement.Models.Dashboard;

/// <summary>
/// اطلاعات یک فعالیت برای نمایش در داشبورد
/// </summary>
public sealed class RecentActivityItem
{
    public string Description { get; init; } = string.Empty;

    public string ActionType { get; init; } = string.Empty;

    public DateTime ActivityDate { get; init; }

    // تبدیل نوع عملیات به عبارت فارسی
    public string ActionText => ActionType switch
    {
        "Create" => "ایجاد شد",
        "Update" => "ویرایش شد",
        _ => "ثبت شد"
    };

    // نمایش تاریخ به تقویم شمسی
    public string FormattedDate
    {
        get
        {
            var calendar = new PersianCalendar();

            return $"{calendar.GetYear(ActivityDate):0000}/" +
                   $"{calendar.GetMonth(ActivityDate):00}/" +
                   $"{calendar.GetDayOfMonth(ActivityDate):00} " +
                   $"{ActivityDate:HH:mm}";
        }
    }
}