namespace ChanelManagement.Models.Dashboard;

/// <summary>
/// آمار کلی موردنیاز داشبورد
/// </summary>
public sealed class DashboardStatistics
{
    public int ContentsCount { get; init; }

    public int ProductionsCount { get; init; }

    public int PublicationsCount { get; init; }

    public int InProgressCount { get; init; }

    public int UnpublishedProductionsCount { get; init; }

    public int UnproducedContentsCount { get; init; }
}