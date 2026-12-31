using ChanelManagement.Class;
using ChanelManagement.Data;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace ChanelManagement.Services;

/// <summary>
/// مدیریت یکپارچه موضوعات؛ موضوع اول و دوم از همین جدول خوانده می‌شوند.
/// </summary>
public sealed class TopicService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public TopicService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<Topic>> GetTopicsAsync(string searchText = "",
        bool includeInactive = true, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Topics.AsNoTracking();

        if (!includeInactive)
            query = query.Where(x => x.IsActive);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x => x.Title.Contains(term));
        }

        return await query.OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }


    /// <summary>
    /// فهرست موضوعات قابل انتخاب در ComboBox موضوع اول یا دوم.
    /// موضوع غیرفعال فقط برای حفظ انتخاب فعلی قابل نمایش است و موضوع انتخاب‌شده در فیلد مقابل حذف می‌شود.
    /// </summary>
    public async Task<List<Topic>> GetTopicsForSelectionAsync(
        int? currentTopicId = null,
        int? otherSelectedTopicId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.Topics.AsNoTracking()
            .Where(x => x.IsActive || (currentTopicId.HasValue && x.Id == currentTopicId.Value));

        if (otherSelectedTopicId.HasValue)
            query = query.Where(x => x.Id != otherSelectedTopicId.Value);

        return await query.OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task SaveTopicAsync(int? topicId, string title, bool isActive,
        CancellationToken cancellationToken = default)
    {
        title = (title ?? string.Empty).Trim();
        if (title.Length == 0)
            throw new ArgumentException("عنوان موضوع را وارد کنید.");
        if (title.Length > 150)
            throw new ArgumentException("عنوان موضوع نباید بیشتر از ۱۵۰ نویسه باشد.");

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        string normalized = NormalizeTitle(title);
        var existingTitles = await db.Topics.AsNoTracking()
            .Where(x => !topicId.HasValue || x.Id != topicId.Value)
            .Select(x => new { x.Id, x.Title })
            .ToListAsync(cancellationToken);

        if (existingTitles.Any(x => NormalizeTitle(x.Title) == normalized))
            throw new InvalidOperationException("موضوعی با این عنوان یا شکل نوشتاری معادل آن قبلاً ثبت شده است.");

        bool isNew = !topicId.HasValue;
        Topic topic;

        if (topicId.HasValue)
        {
            topic = await db.Topics.FirstOrDefaultAsync(
                x => x.Id == topicId.Value, cancellationToken)
                ?? throw new InvalidOperationException("موضوع موردنظر پیدا نشد.");

            topic.Title = title;
            topic.IsActive = isActive;
        }
        else
        {
            topic = new Topic { Title = title, IsActive = isActive };
            db.Topics.Add(topic);
        }

        await db.SaveChangesAsync(cancellationToken);

        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.Topic,
            EntityId = topic.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"موضوع «{topic.Title}»",
            ActivityDate = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public static void ValidateDistinctSelection(int? primaryTopicId, int? secondaryTopicId)
    {
        if (primaryTopicId.HasValue && primaryTopicId == secondaryTopicId)
            throw new InvalidOperationException("موضوع اول و موضوع دوم نمی‌توانند یکسان باشند.");
    }

    /// <summary>
    /// یکسان‌سازی فاصله‌ها و حروف عربی/فارسی برای تشخیص عنوان تکراری.
    /// عنوان ذخیره‌شده تغییر نمی‌کند.
    /// </summary>
    public static string NormalizeTitle(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var builder = new StringBuilder(value.Length);
        bool previousWasSpace = false;

        foreach (char original in value.Trim())
        {
            char c = original switch
            {
                'ي' or 'ى' => 'ی',
                'ك' => 'ک',
                '\u0640' => '\0',
                '\u200c' => ' ',
                _ => original
            };

            if (c == '\0')
                continue;

            if (char.IsWhiteSpace(c))
            {
                if (!previousWasSpace)
                    builder.Append(' ');
                previousWasSpace = true;
            }
            else
            {
                builder.Append(c);
                previousWasSpace = false;
            }
        }

        return builder.ToString().Trim().Normalize(NormalizationForm.FormKC).ToUpperInvariant();
    }
}
