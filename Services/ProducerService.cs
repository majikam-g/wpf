using ChanelManagement.Class;
using ChanelManagement.Data;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace ChanelManagement.Services;

/// <summary>
/// عملیات خواندن و ذخیره‌سازی اطلاعات تولیدکنندگان
/// </summary>
public sealed class ProducerService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public ProducerService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<Producer>> GetProducersAsync(
        string searchText = "",
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.Producers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x => x.FullName.Contains(term));
        }

        return await query
            .OrderBy(x => x.FullName)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<string> GetFolderPathAsync(
        string fullName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return string.Empty;

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var settings = await db.AppSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);

        if (settings is null || string.IsNullOrWhiteSpace(settings.ProductionRootPath))
            return string.Empty;

        return Path.Combine(settings.ProductionRootPath.Trim(), SanitizeFolderName(fullName.Trim()));
    }

    public async Task SaveAsync(
        int? producerId,
        string fullName,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        fullName = fullName.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("نام تولیدکننده را وارد کنید.");

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        bool duplicate = await db.Producers.AnyAsync(
            x => x.FullName.ToLower() == fullName.ToLower() &&
                 (!producerId.HasValue || x.Id != producerId.Value),
            cancellationToken);

        if (duplicate)
            throw new InvalidOperationException("این نام قبلاً ثبت شده است.");

        var settings = await db.AppSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);

        if (settings is null || string.IsNullOrWhiteSpace(settings.ProductionRootPath))
            throw new InvalidOperationException("مسیر ذخیره‌سازی تولیدات در تنظیمات برنامه مشخص نشده است.");

        string folderName = SanitizeFolderName(fullName);
        if (string.IsNullOrWhiteSpace(folderName))
            throw new InvalidOperationException("نام تولیدکننده معتبر نیست.");

        // مسیر فقط در دیتابیس ذخیره می‌شود و برای نمایش/استفاده‌های بعدی است.
        string folderPath = Path.Combine(settings.ProductionRootPath.Trim(), folderName);

        bool isNew = !producerId.HasValue;
        Producer producer;

        if (producerId.HasValue)
        {
            producer = await db.Producers.FirstOrDefaultAsync(
                x => x.Id == producerId.Value, cancellationToken)
                ?? throw new InvalidOperationException("تولیدکننده موردنظر پیدا نشد.");
        }
        else
        {
            producer = new Producer();
            db.Producers.Add(producer);
        }

        producer.FullName = fullName;
        producer.IsActive = isActive;
        producer.FolderPath = folderPath;

        await db.SaveChangesAsync(cancellationToken);

        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.Producer,
            EntityId = producer.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"تولیدکننده «{producer.FullName}»",
            ActivityDate = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static string SanitizeFolderName(string value)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        return string.Concat(value.Select(c => invalidChars.Contains(c) ? '_' : c)).Trim();
    }
}
