using ChanelManagement.Class;
using ChanelManagement.Data;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace ChanelManagement.Services;

/// <summary>
/// خواندن و ذخیره تنظیمات عمومی برنامه
/// </summary>
public sealed class SettingsService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public SettingsService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<bool> HasStoredSettingsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.AppSettings.AnyAsync(x => x.Id == 1, cancellationToken);
    }

    public async Task<AppSetting> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var settings = await db.AppSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);

        string root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "ProjectManager");

        if (settings is null)
        {
            return new AppSetting
            {
                Id = 1,
                ProductionRootPath = Path.Combine(root, "تولیدات"),
                ContentRootPath = Path.Combine(root, "محتوا"),
                NextProductionNumber = 1000,
                NextContentNumber = 1000,
                NextPublicationNumber = 1000
            };
        }

        // اگر رکورد تنظیمات قدیمی فقط برای مسیر پشتیبان ساخته شده باشد،
        // مسیرهای اصلی از مقدار پیش‌فرض سازگار با نسخه قبلی پر می‌شوند.
        if (string.IsNullOrWhiteSpace(settings.ProductionRootPath))
            settings.ProductionRootPath = Path.Combine(root, "تولیدات");

        if (string.IsNullOrWhiteSpace(settings.ContentRootPath))
            settings.ContentRootPath = Path.Combine(root, "محتوا");

        return settings;
    }

    public async Task SaveStoragePathsAsync(string productionPath, string contentPath,
        bool confirmChange, CancellationToken cancellationToken = default)
    {
        productionPath = NormalizePath(productionPath);
        contentPath = NormalizePath(contentPath);

        if (string.IsNullOrWhiteSpace(productionPath) || string.IsNullOrWhiteSpace(contentPath))
            throw new InvalidOperationException("هر دو مسیر ذخیره‌سازی باید مشخص شوند.");

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var settings = await db.AppSettings.FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);
        bool isNew = settings is null;

        if (settings is null)
        {
            settings = new AppSetting { Id = 1 };
            db.AppSettings.Add(settings);
        }
        else
        {
            bool productionPathChanged =
                !string.IsNullOrWhiteSpace(settings.ProductionRootPath) &&
                !string.Equals(settings.ProductionRootPath, productionPath, StringComparison.OrdinalIgnoreCase);

            bool contentPathChanged =
                !string.IsNullOrWhiteSpace(settings.ContentRootPath) &&
                !string.Equals(settings.ContentRootPath, contentPath, StringComparison.OrdinalIgnoreCase);

            if (!confirmChange && (productionPathChanged || contentPathChanged))
                throw new InvalidOperationException("برای تغییر مسیرهای ذخیره‌سازی باید تأیید کاربر دریافت شود.");
        }

        // مطابق نسخه قبلی، فقط مسیر ثبت‌های جدید تغییر می‌کند.
        Directory.CreateDirectory(productionPath);
        Directory.CreateDirectory(contentPath);

        settings.ProductionRootPath = productionPath;
        settings.ContentRootPath = contentPath;
        await db.SaveChangesAsync(cancellationToken);

        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.StorageSettings,
            EntityId = settings.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = "مسیرهای ذخیره‌سازی محتوا و تولید تغییر کردند.",
            ActivityDate = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SaveBackupFolderAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        backupPath = NormalizePath(backupPath);
        if (string.IsNullOrWhiteSpace(backupPath))
            throw new InvalidOperationException("مسیر پوشه پشتیبان‌گیری را انتخاب کنید.");

        Directory.CreateDirectory(backupPath);

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var settings = await db.AppSettings.FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);

        if (settings is null)
        {
            string root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "ProjectManager");

            settings = new AppSetting
            {
                Id = 1,
                ProductionRootPath = Path.Combine(root, "تولیدات"),
                ContentRootPath = Path.Combine(root, "محتوا")
            };
            db.AppSettings.Add(settings);
        }

        settings.BackupFolderPath = backupPath;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        return Path.GetFullPath(path.Trim());
    }
}