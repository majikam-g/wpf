using ChanelManagement.Data;
using ChanelManagement.Models.Dashboard;
using Microsoft.EntityFrameworkCore;

namespace ChanelManagement.Services;

/// <summary>
/// دریافت اطلاعات و آمار موردنیاز داشبورد
/// </summary>
public sealed class DashboardService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public DashboardService(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <summary>
    /// دریافت آمار کلی سیستم
    /// </summary>
    public async Task<DashboardStatistics> GetStatisticsAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await _contextFactory.CreateDbContextAsync(cancellationToken);

        // تعداد کل محتواها
        var contentsCount = await db.Contents
            .CountAsync(cancellationToken);

        // تعداد کل تولیدات تکمیل‌شده
        var productionsCount = await db.Productions
            .CountAsync(
                p => p.ProductionDate != null,
                cancellationToken);

        // تعداد کل انتشارها، شامل آثار تأمینی
        var publicationsCount = await db.Publications
            .CountAsync(cancellationToken);

        // تولیداتی که هنوز تاریخ تولید ندارند
        var inProgressCount = await db.Productions
            .CountAsync(
                p => p.ProductionDate == null,
                cancellationToken);

        // تولیدات تکمیل‌شده‌ای که هنوز منتشر نشده‌اند
        var unpublishedProductionsCount = await db.Productions
            .CountAsync(
                p => p.ProductionDate != null &&
                     !p.Publications.Any(),
                cancellationToken);

        // محتواهایی که هنوز هیچ تولید مرتبطی ندارند
        var unproducedContentsCount = await db.Contents
            .CountAsync(
                c => !c.Productions.Any(),
                cancellationToken);

        return new DashboardStatistics
        {
            ContentsCount = contentsCount,
            ProductionsCount = productionsCount,
            PublicationsCount = publicationsCount,
            InProgressCount = inProgressCount,
            UnpublishedProductionsCount = unpublishedProductionsCount,
            UnproducedContentsCount = unproducedContentsCount
        };
    }

    /// <summary>
    /// دریافت ۱۰ فعالیت آخر سیستم
    /// </summary>
    public async Task<List<RecentActivityItem>> GetRecentActivitiesAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await _contextFactory.CreateDbContextAsync(cancellationToken);

        var activities = await db.ActivityLogs
            .AsNoTracking()
            .OrderByDescending(x => x.ActivityDate)
            .ThenByDescending(x => x.Id)
            .Take(10)
            .Select(x => new
            {
                x.Description,
                x.ActionType,
                x.ActivityDate
            })
            .ToListAsync(cancellationToken);

        return activities.Select(x => new RecentActivityItem
        {
            Description = x.Description,
            ActionType = x.ActionType,
            ActivityDate = x.ActivityDate
        }).ToList();
    }
}