using ChanelManagement.Class;
using ChanelManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace ChanelManagement.Services;

/// <summary>
/// عملیات دریافت و ذخیره موضوعات اصلی و فرعی
/// </summary>
public sealed class TopicService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public TopicService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<MainTopic>> GetMainTopicsAsync(
        string searchText = "",
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.MainTopics.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x => x.Title.Contains(term));
        }

        return await query.OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task<List<SubTopic>> GetSubTopicsAsync(
        int mainTopicId,
        string searchText = "",
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.SubTopics.AsNoTracking()
            .Where(x => x.MainTopicId == mainTopicId);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x => x.Title.Contains(term));
        }

        return await query.OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task<List<MainTopic>> GetMainTopicsForSubTopicAsync(
        int? currentMainTopicId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.MainTopics.AsNoTracking();

        query = currentMainTopicId.HasValue
            ? query.Where(x => x.IsActive || x.Id == currentMainTopicId.Value)
            : query.Where(x => x.IsActive);

        return await query.OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task SaveMainTopicAsync(
        int? topicId,
        string title,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        title = ValidateTitle(title);
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        string normalizedTitle = title.ToLower();
        bool duplicate = await db.MainTopics.AnyAsync(
            x => x.Title.ToLower() == normalizedTitle &&
                 (!topicId.HasValue || x.Id != topicId.Value),
            cancellationToken);

        if (duplicate)
            throw new InvalidOperationException("این موضوع اصلی قبلاً ثبت شده است.");

        bool isNew = !topicId.HasValue;
        MainTopic topic;

        if (topicId.HasValue)
        {
            topic = await db.MainTopics.FirstOrDefaultAsync(
                x => x.Id == topicId.Value, cancellationToken)
                ?? throw new InvalidOperationException("موضوع اصلی موردنظر پیدا نشد.");

            bool wasActive = topic.IsActive;
            topic.Title = title;
            topic.IsActive = isActive;

            // با غیرفعال‌شدن موضوع اصلی، زیرموضوع‌های فعال آن نیز غیرفعال می‌شوند.
            if (wasActive && !isActive)
            {
                var activeSubTopics = await db.SubTopics
                    .Where(x => x.MainTopicId == topic.Id && x.IsActive)
                    .ToListAsync(cancellationToken);

                foreach (var subTopic in activeSubTopics)
                    subTopic.IsActive = false;
            }
        }
        else
        {
            topic = new MainTopic { Title = title, IsActive = true };
            db.MainTopics.Add(topic);
        }

        await db.SaveChangesAsync(cancellationToken);

        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.MainTopic,
            EntityId = topic.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"موضوع اصلی «{topic.Title}»",
            ActivityDate = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SaveSubTopicAsync(
        int? topicId,
        int mainTopicId,
        string title,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        title = ValidateTitle(title);
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var mainTopic = await db.MainTopics.FirstOrDefaultAsync(
            x => x.Id == mainTopicId, cancellationToken)
            ?? throw new InvalidOperationException("موضوع اصلی انتخاب‌شده پیدا نشد.");

        SubTopic? existingTopic = null;
        if (topicId.HasValue)
        {
            existingTopic = await db.SubTopics.FirstOrDefaultAsync(
                x => x.Id == topicId.Value, cancellationToken)
                ?? throw new InvalidOperationException("موضوع فرعی موردنظر پیدا نشد.");
        }

        // موضوع اصلی غیرفعال فقط برای حفظ زیرموضوع غیرفعال فعلی قابل انتخاب است.
        bool isCurrentParent = existingTopic is not null &&
                               existingTopic.MainTopicId == mainTopicId;

        if (!mainTopic.IsActive && (!isCurrentParent || isActive))
            throw new InvalidOperationException(
                "موضوع اصلی انتخاب‌شده غیرفعال است. ابتدا آن را فعال کنید.");

        string normalizedTitle = title.ToLower();
        bool duplicate = await db.SubTopics.AnyAsync(
            x => x.MainTopicId == mainTopicId &&
                 x.Title.ToLower() == normalizedTitle &&
                 (!topicId.HasValue || x.Id != topicId.Value),
            cancellationToken);

        if (duplicate)
            throw new InvalidOperationException(
                "این موضوع فرعی قبلاً برای موضوع اصلی انتخاب‌شده ثبت شده است.");

        bool isNew = !topicId.HasValue;
        SubTopic topic;

        if (existingTopic is not null)
        {
            topic = existingTopic;
            topic.Title = title;
            topic.MainTopicId = mainTopicId;
            topic.IsActive = isActive;
        }
        else
        {
            topic = new SubTopic
            {
                Title = title,
                MainTopicId = mainTopicId,
                IsActive = true
            };
            db.SubTopics.Add(topic);
        }

        await db.SaveChangesAsync(cancellationToken);

        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.SubTopic,
            EntityId = topic.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"زیرموضوع «{topic.Title}» از موضوع «{mainTopic.Title}»",
            ActivityDate = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static string ValidateTitle(string title)
    {
        title = title?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("عنوان موضوع را وارد کنید.");

        if (title.Length > 150)
            throw new ArgumentException("عنوان موضوع نباید بیشتر از ۱۵۰ نویسه باشد.");

        return title;
    }
}
