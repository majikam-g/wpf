using ChanelManagement.Class;
using ChanelManagement.Data;
using ChanelManagement.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace ChanelManagement.Services;

/// <summary>
/// عملیات فهرست، دریافت و ذخیره محتواها
/// </summary>
public sealed class ContentService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public ContentService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<ContentListItem>> GetContentsAsync(
        string searchText = "",
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.Contents.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x =>
                x.Code.Contains(term) ||
                x.Title.Contains(term) ||
                x.ContentProducer.FullName.Contains(term) ||
                x.PrimaryTopic.Title.Contains(term) ||
                (x.SecondaryTopic != null && x.SecondaryTopic.Title.Contains(term)) ||
                x.Description.Contains(term));
        }

        return await query
            .OrderByDescending(x => x.ContentDate)
            .ThenByDescending(x => x.Id)
            .Select(x => new ContentListItem
            {
                Id = x.Id,
                Code = x.Code,
                ContentDate = x.ContentDate,
                Title = x.Title,
                ContentProducerName = x.ContentProducer.FullName,
                PrimaryTopicTitle = x.PrimaryTopic.Title,
                SecondaryTopicTitle = x.SecondaryTopic == null ? string.Empty : x.SecondaryTopic.Title,
                StoragePath = x.StoragePath,
                Description = x.Description
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Content?> GetContentAsync(
        int contentId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.Contents.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == contentId, cancellationToken);
    }

    public async Task<List<ContentProducer>> GetContentProducersAsync(
        int? currentProducerId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.ContentProducers.AsNoTracking()
            .Where(x => x.IsActive ||
                        (currentProducerId.HasValue && x.Id == currentProducerId.Value))
            .OrderBy(x => x.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task<string> GetNextContentCodeAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var settings = await db.AppSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken)
            ?? throw new InvalidOperationException("تنظیمات برنامه پیدا نشد.");

        int number = settings.NextContentNumber;
        string code;

        do
        {
            code = "10" + number;
            number = checked(number + 1);
        }
        while (await db.Contents.AsNoTracking().AnyAsync(x => x.Code == code, cancellationToken));

        return code;
    }

    public async Task<string> GetStoragePathAsync(int producerId, string code, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var producer = await db.ContentProducers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == producerId, cancellationToken)
            ?? throw new InvalidOperationException("تهیه‌کننده محتوا پیدا نشد.");
        var settings = await db.AppSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken)
            ?? throw new InvalidOperationException("تنظیمات برنامه پیدا نشد.");

        if (string.IsNullOrWhiteSpace(settings.ContentRootPath))
            throw new InvalidOperationException("مسیر ذخیره‌سازی محتوا در تنظیمات برنامه مشخص نشده است.");

        string producerFolder = !string.IsNullOrWhiteSpace(producer.FolderPath)
            ? producer.FolderPath
            : Path.Combine(settings.ContentRootPath, SanitizeFolderName(producer.FullName));

        return Path.Combine(producerFolder, code);
    }

    public async Task SaveAsync(
        int? contentId,
        DateTime contentDate,
        int contentProducerId,
        string title,
        int primaryTopicId,
        int? secondaryTopicId,
        string description,
        CancellationToken cancellationToken = default)
    {
        title = (title ?? string.Empty).Trim();
        description = (description ?? string.Empty).Trim();

        if (title.Length == 0)
            throw new ArgumentException("عنوان محتوا را وارد کنید.");

        if (title.Length > 300)
            throw new ArgumentException("عنوان محتوا نباید بیشتر از ۳۰۰ نویسه باشد.");

        TopicService.ValidateDistinctSelection(primaryTopicId, secondaryTopicId);

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var producer = await db.ContentProducers
            .FirstOrDefaultAsync(x => x.Id == contentProducerId, cancellationToken)
            ?? throw new InvalidOperationException("تهیه‌کننده محتوا پیدا نشد.");

        if (!producer.IsActive && !contentId.HasValue)
            throw new InvalidOperationException("تهیه‌کننده انتخاب‌شده غیرفعال است.");

        var primaryTopic = await db.Topics
            .FirstOrDefaultAsync(x => x.Id == primaryTopicId, cancellationToken)
            ?? throw new InvalidOperationException("موضوع اول پیدا نشد.");

        if (!primaryTopic.IsActive && !contentId.HasValue)
            throw new InvalidOperationException("موضوع اول غیرفعال است و برای ثبت محتوای جدید قابل انتخاب نیست.");

        if (secondaryTopicId.HasValue)
        {
            var secondaryTopic = await db.Topics
                .FirstOrDefaultAsync(x => x.Id == secondaryTopicId.Value, cancellationToken)
                ?? throw new InvalidOperationException("موضوع دوم پیدا نشد.");

            if (!secondaryTopic.IsActive && !contentId.HasValue)
                throw new InvalidOperationException("موضوع دوم غیرفعال است و برای ثبت محتوای جدید قابل انتخاب نیست.");
        }

        var settings = await db.AppSettings
            .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);

        if (settings is null || string.IsNullOrWhiteSpace(settings.ContentRootPath))
            throw new InvalidOperationException("مسیر ذخیره‌سازی محتوا در تنظیمات برنامه مشخص نشده است.");

        bool isNew = !contentId.HasValue;
        bool producerChanged = false;
        Content content;

        if (contentId.HasValue)
        {
            content = await db.Contents
                .FirstOrDefaultAsync(x => x.Id == contentId.Value, cancellationToken)
                ?? throw new InvalidOperationException("محتوای موردنظر پیدا نشد.");

            producerChanged = content.ContentProducerId != contentProducerId;

            // انتقال نیمه‌تمام یا پوشه موجود نباید با تغییر ساده مسیر، از دسترس خارج شود.
            if (producerChanged)
            {
                bool hasPendingTransfer = await db.ContentFolderTransfers.AnyAsync(
                    x => x.ContentId == content.Id && x.Status != "Completed",
                    cancellationToken);

                if (hasPendingTransfer)
                    throw new InvalidOperationException(
                        "برای این محتوا انتقال پوشه ناتمام وجود دارد؛ ابتدا وضعیت انتقال را مشخص کنید.");

                if (Directory.Exists(content.StoragePath))
                {
                    throw new InvalidOperationException(
                        "پوشه این محتوا موجود است. تغییر تهیه‌کننده نیازمند انتقال واقعی پوشه است.");
                }
            }
        }
        else
        {
            content = new Content();

            string newCode;
            do
            {
                newCode = "10" + settings.NextContentNumber;
                settings.NextContentNumber = checked(settings.NextContentNumber + 1);
            }
            while (await db.Contents.AnyAsync(x => x.Code == newCode, cancellationToken));

            content.Code = newCode;
            db.Contents.Add(content);
        }

        string producerFolder = !string.IsNullOrWhiteSpace(producer.FolderPath)
            ? producer.FolderPath
            : Path.Combine(settings.ContentRootPath, SanitizeFolderName(producer.FullName));

        producer.FolderPath = producerFolder;

        content.ContentDate = DateOnly.FromDateTime(contentDate);
        content.ContentProducerId = contentProducerId;
        content.Title = title;
        content.PrimaryTopicId = primaryTopicId;
        content.SecondaryTopicId = secondaryTopicId;
        content.Description = description;

        // در ویرایش عادی، مسیر فعلی حفظ می‌شود تا فایل‌های قدیمی جابه‌جا یا گم نشوند.
        if (isNew ||
            producerChanged ||
            string.IsNullOrWhiteSpace(content.StoragePath))
        {
            content.StoragePath = Path.Combine(producerFolder, content.Code);
        }

        await db.SaveChangesAsync(cancellationToken);

        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.Content,
            EntityId = content.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"محتوا «{content.Title}»",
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