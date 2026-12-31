using ChanelManagement.Class;
using ChanelManagement.Data;
using ChanelManagement.Models.Common;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace ChanelManagement.Services;

/// <summary>
/// عملیات مدیریت تهیه‌کنندگان محتوا
/// </summary>
public sealed class ContentProducerService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public ContentProducerService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <summary>
    /// دریافت یک صفحه از فهرست تهیه‌کنندگان محتوا
    /// </summary>
    public async Task<PagedResult<ContentProducer>> GetPageAsync(
        string searchText,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        await using var db =
            await _contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.ContentProducers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x => x.FullName.Contains(term));
        }

        int totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.FullName)
            .ThenBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ContentProducer>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    /// <summary>
    /// ثبت یا ویرایش تهیه‌کننده محتوا
    /// </summary>
    public async Task SaveAsync(
        int? producerId,
        string fullName,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        fullName = fullName.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("نام تهیه‌کننده محتوا را وارد کنید.");

        await using var db =
            await _contextFactory.CreateDbContextAsync(cancellationToken);

        bool duplicate = await db.ContentProducers.AnyAsync(
            x => x.FullName.ToLower() == fullName.ToLower() &&
                 (!producerId.HasValue || x.Id != producerId.Value),
            cancellationToken);

        if (duplicate)
            throw new InvalidOperationException("این نام قبلاً ثبت شده است.");

        var settings = await db.AppSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);

        if (settings is null || string.IsNullOrWhiteSpace(settings.ContentRootPath))
            throw new InvalidOperationException(
                "مسیر ذخیره‌سازی محتوا در تنظیمات برنامه مشخص نشده است.");

        string rootPath = settings.ContentRootPath.Trim();
        string folderName = SanitizeFolderName(fullName);

        if (string.IsNullOrWhiteSpace(folderName))
            throw new InvalidOperationException("نام تهیه‌کننده برای ساخت پوشه معتبر نیست.");

        string newFolderPath = Path.Combine(rootPath, folderName);

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        bool isNew = !producerId.HasValue;
        ContentProducer producer;
        string oldFolderPath = string.Empty;
        bool folderMoved = false;

        if (producerId.HasValue)
        {
            producer = await db.ContentProducers
                .FirstOrDefaultAsync(x => x.Id == producerId.Value, cancellationToken)
                ?? throw new InvalidOperationException("تهیه‌کننده موردنظر پیدا نشد.");

            oldFolderPath = producer.FolderPath ?? string.Empty;
        }
        else
        {
            producer = new ContentProducer();
            db.ContentProducers.Add(producer);
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(oldFolderPath) &&
                Directory.Exists(oldFolderPath) &&
                !PathsEqual(oldFolderPath, newFolderPath))
            {
                if (Directory.Exists(newFolderPath))
                    throw new IOException(
                        "پوشه‌ای با نام جدید از قبل وجود دارد. ابتدا وضعیت آن را بررسی کنید.");

                Directory.Move(oldFolderPath, newFolderPath);
                folderMoved = true;

                string oldRoot = Path.GetFullPath(oldFolderPath)
                    .TrimEnd(Path.DirectorySeparatorChar,
                             Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;

                var contents = await db.Contents
                    .Where(x => x.ContentProducerId == producer.Id)
                    .ToListAsync(cancellationToken);

                foreach (var content in contents)
                {
                    if (string.IsNullOrWhiteSpace(content.StoragePath))
                        continue;

                    string fullContentPath = Path.GetFullPath(content.StoragePath);

                    if (!fullContentPath.StartsWith(
                        oldRoot, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string relativePath = Path.GetRelativePath(
                        oldFolderPath, fullContentPath);

                    content.StoragePath = Path.Combine(newFolderPath, relativePath);
                }
            }

            producer.FullName = fullName;
            producer.IsActive = isActive;
            producer.FolderPath = newFolderPath;

            await db.SaveChangesAsync(cancellationToken);

            db.ActivityLogs.Add(new ActivityLog
            {
                EntityType = ActivityEntityTypes.ContentProducer,
                EntityId = producer.Id,
                ActionType = isNew
                    ? ActivityActionTypes.Create
                    : ActivityActionTypes.Update,
                Description = $"تهیه‌کننده محتوا «{producer.FullName}»",
                ActivityDate = DateTime.Now
            });

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);

            if (folderMoved &&
                Directory.Exists(newFolderPath) &&
                !Directory.Exists(oldFolderPath))
            {
                Directory.Move(newFolderPath, oldFolderPath);
            }

            throw;
        }
    }

    private static string SanitizeFolderName(string value)
    {
        var invalidChars = Path.GetInvalidFileNameChars();

        return string.Concat(value.Select(
            c => invalidChars.Contains(c) ? '_' : c)).Trim();
    }

    private static bool PathsEqual(string first, string second)
    {
        return string.Equals(
            Path.GetFullPath(first).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar),
            Path.GetFullPath(second).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);
    }
}