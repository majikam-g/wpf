using ChanelManagement.Class;
using ChanelManagement.Data;
using ChanelManagement.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace ChanelManagement.Services;

/// <summary>
/// عملیات فهرست، دریافت اطلاعات پایه و ذخیره انتشارها
/// </summary>
public sealed class PublicationService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public PublicationService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<PublicationListItem>> GetPublicationsAsync(
        string searchText = "", CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Publications.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x =>
                x.Code.Contains(term) ||
                x.Title.Contains(term) ||
                x.Link.Contains(term) ||
                (x.ProductionId.HasValue && x.Production!.Title.Contains(term)) ||
                (!x.ProductionId.HasValue && x.PrimaryTopic != null && x.PrimaryTopic.Title.Contains(term)) ||
                (!x.ProductionId.HasValue && x.SecondaryTopic != null && x.SecondaryTopic.Title.Contains(term)) ||
                (!x.ProductionId.HasValue && x.ProductionFormat != null && x.ProductionFormat.Title.Contains(term)));
        }

        var rows = await query
            .OrderByDescending(x => x.PublicationDate)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.PublicationDate,
                x.Title,
                SourceType = x.ProductionId.HasValue ? "تولید خودمان" : "تأمینی",
                PrimaryTopicTitle = x.ProductionId.HasValue
                    ? (x.Production!.PrimaryTopic == null ? "" : x.Production.PrimaryTopic.Title)
                    : (x.PrimaryTopic == null ? "" : x.PrimaryTopic.Title),
                SecondaryTopicTitle = x.ProductionId.HasValue
                    ? (x.Production!.SecondaryTopic == null ? "" : x.Production.SecondaryTopic.Title)
                    : (x.SecondaryTopic == null ? "" : x.SecondaryTopic.Title),
                FormatTitle = x.ProductionId.HasValue
                    ? x.Production!.ProductionFormat.Title
                    : (x.ProductionFormat == null ? "" : x.ProductionFormat.Title),
                x.Link
            })
            .ToListAsync(cancellationToken);

        return rows.Select(x => new PublicationListItem
        {
            Id = x.Id,
            Code = x.Code,
            PublicationDate = x.PublicationDate.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
            Title = x.Title,
            SourceType = x.SourceType,
            PrimaryTopicTitle = x.PrimaryTopicTitle,
            SecondaryTopicTitle = x.SecondaryTopicTitle,
            FormatTitle = x.FormatTitle,
            Link = x.Link
        }).ToList();
    }

    public async Task<string> GetNextCodeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var settings = await db.AppSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == 1, cancellationToken)
            ?? throw new InvalidOperationException("تنظیمات شماره‌گذاری انتشار پیدا نشد.");

        int number = settings.NextPublicationNumber;
        while (await db.Publications.AnyAsync(x => x.Code == "30" + number.ToString(CultureInfo.InvariantCulture), cancellationToken))
            number = checked(number + 1);

        return "30" + number.ToString(CultureInfo.InvariantCulture);
    }

    public async Task<List<Topic>> GetTopicsAsync(
        int? currentTopicId = null, int? otherTopicId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Topics.AsNoTracking()
            .Where(x => x.IsActive || (currentTopicId.HasValue && x.Id == currentTopicId.Value));
        if (otherTopicId.HasValue)
            query = query.Where(x => x.Id != otherTopicId.Value);
        return await query.OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task<List<ProductionFormat>> GetFormatsAsync(
        int? currentFormatId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.ProductionFormats.AsNoTracking()
            .Where(x => x.IsActive || (currentFormatId.HasValue && x.Id == currentFormatId.Value))
            .OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task<List<Production>> GetProductionsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Productions.AsNoTracking()
            .Include(x => x.Content)
            .OrderByDescending(x => x.ProductionDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<PublicationEditData?> GetPublicationAsync(
        int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var publication = await db.Publications.AsNoTracking()
            .Include(x => x.Production)
                .ThenInclude(x => x!.PrimaryTopic)
            .Include(x => x.Production)
                .ThenInclude(x => x!.SecondaryTopic)
            .Include(x => x.Production)
                .ThenInclude(x => x!.ProductionFormat)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (publication is null)
            return null;

        string quantityText = string.Empty;
        if (publication.Production is { } production)
        {
            quantityText = FormatQuantity(production.Quantity, production.ProductionFormat.QuantityUnit);
            return new PublicationEditData
            {
                Publication = publication,
                ProductionTitle = production.Title,
                ProductionPrimaryTopicTitle = production.PrimaryTopic?.Title ?? "",
                ProductionSecondaryTopicTitle = production.SecondaryTopic?.Title ?? "",
                ProductionFormatTitle = production.ProductionFormat.Title,
                ProductionQuantityText = quantityText
            };
        }

        return new PublicationEditData { Publication = publication };
    }

    public async Task<PublicationEditData?> GetPublicationAsyncForProduction(
        int productionId, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var production = await db.Productions.AsNoTracking()
            .Include(x => x.PrimaryTopic)
            .Include(x => x.SecondaryTopic)
            .Include(x => x.ProductionFormat)
            .FirstOrDefaultAsync(x => x.Id == productionId, cancellationToken);

        if (production is null)
            return null;

        return new PublicationEditData
        {
            ProductionTitle = production.Title,
            ProductionPrimaryTopicTitle = production.PrimaryTopic?.Title ?? "",
            ProductionSecondaryTopicTitle = production.SecondaryTopic?.Title ?? "",
            ProductionFormatTitle = production.ProductionFormat.Title,
            ProductionQuantityText = FormatQuantity(production.Quantity, production.ProductionFormat.QuantityUnit)
        };
    }

    public async Task SaveAsync(
        int? id, DateTime publicationDate, string title, string link, string description,
        int? productionId, int? primaryTopicId, int? secondaryTopicId,
        int? formatId, decimal? quantity, CancellationToken cancellationToken = default)
    {
        title = (title ?? string.Empty).Trim();
        link = (link ?? string.Empty).Trim();
        description = (description ?? string.Empty).Trim();

        if (title.Length == 0) throw new ArgumentException("عنوان انتشار را وارد کنید.");
        if (title.Length > 300) throw new ArgumentException("عنوان انتشار نباید بیشتر از ۳۰۰ کاراکتر باشد.");
        if (link.Length > 2000) throw new ArgumentException("لینک نباید بیشتر از ۲۰۰۰ کاراکتر باشد.");
        if (description.Length > 2000) throw new ArgumentException("شرح انتشار نباید بیشتر از ۲۰۰۰ کاراکتر باشد.");

        bool isOwnProduction = productionId.HasValue;
        if (!isOwnProduction)
        {
            if (!primaryTopicId.HasValue || primaryTopicId.Value <= 0)
                throw new InvalidOperationException("موضوع اول را انتخاب کنید.");
            if (!formatId.HasValue || formatId.Value <= 0)
                throw new InvalidOperationException("قالب اثر را انتخاب کنید.");
            TopicService.ValidateDistinctSelection(primaryTopicId, secondaryTopicId);
            if (!quantity.HasValue || quantity.Value <= 0)
                throw new InvalidOperationException("مقدار یا مدت اثر باید بیشتر از صفر باشد.");
        }

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        bool isNew = !id.HasValue;
        Publication publication;
        if (id.HasValue)
        {
            publication = await db.Publications.FirstOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
                ?? throw new InvalidOperationException("انتشار موردنظر پیدا نشد.");
        }
        else
        {
            publication = new Publication();
            db.Publications.Add(publication);
        }

        if (productionId.HasValue)
        {
            var production = await db.Productions.FirstOrDefaultAsync(x => x.Id == productionId.Value, cancellationToken)
                ?? throw new InvalidOperationException("تولید انتخاب‌شده پیدا نشد.");
        }
        else
        {
            var primary = await db.Topics.FirstOrDefaultAsync(x => x.Id == primaryTopicId!.Value, cancellationToken)
                ?? throw new InvalidOperationException("موضوع اول انتخاب‌شده پیدا نشد.");
            if (!primary.IsActive && (isNew || publication.PrimaryTopicId != primary.Id))
                throw new InvalidOperationException("موضوع اول غیرفعال است.");

            if (secondaryTopicId.HasValue)
            {
                var secondary = await db.Topics.FirstOrDefaultAsync(x => x.Id == secondaryTopicId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("موضوع دوم انتخاب‌شده پیدا نشد.");
                if (!secondary.IsActive && (isNew || publication.SecondaryTopicId != secondary.Id))
                    throw new InvalidOperationException("موضوع دوم غیرفعال است.");
            }

            var format = await db.ProductionFormats.FirstOrDefaultAsync(x => x.Id == formatId!.Value, cancellationToken)
                ?? throw new InvalidOperationException("قالب اثر انتخاب‌شده پیدا نشد.");
            if (!format.IsActive && (isNew || publication.ProductionFormatId != format.Id))
                throw new InvalidOperationException("قالب اثر غیرفعال است.");

            if (format.QuantityUnit == "Minute")
            {
                if (quantity.Value != decimal.Truncate(quantity.Value))
                    throw new InvalidOperationException("مدت اثر باید بر اساس دقیقه و ثانیه کامل وارد شود.");
            }
            else if (format.QuantityUnit != "Count")
            {
                throw new InvalidOperationException("واحد مقدار قالب اثر تعریف نشده است.");
            }
        }

        var settings = await db.AppSettings.FirstOrDefaultAsync(x => x.Id == 1, cancellationToken)
            ?? throw new InvalidOperationException("تنظیمات شماره‌گذاری انتشار پیدا نشد.");

        if (isNew)
        {
            string code;
            do
            {
                code = "30" + settings.NextPublicationNumber.ToString(CultureInfo.InvariantCulture);
                settings.NextPublicationNumber = checked(settings.NextPublicationNumber + 1);
            }
            while (await db.Publications.AnyAsync(x => x.Code == code, cancellationToken));
            publication.Code = code;
        }

        publication.PublicationDate = DateOnly.FromDateTime(publicationDate);
        publication.Title = title;
        publication.Link = link;
        publication.Description = description;
        publication.ProductionId = productionId;
        publication.PrimaryTopicId = productionId.HasValue ? null : primaryTopicId;
        publication.SecondaryTopicId = productionId.HasValue ? null : secondaryTopicId;
        publication.ProductionFormatId = productionId.HasValue ? null : formatId;
        publication.Quantity = productionId.HasValue ? null : quantity;

        await db.SaveChangesAsync(cancellationToken);
        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.Publication,
            EntityId = publication.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"انتشار «{publication.Title}»",
            ActivityDate = DateTime.Now
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public static string FormatQuantity(decimal quantity, string unit)
    {
        if (unit == "Minute")
        {
            int totalSeconds = decimal.ToInt32(Math.Round(quantity, 0, MidpointRounding.AwayFromZero));
            return $"{totalSeconds / 60} دقیقه و {totalSeconds % 60} ثانیه";
        }
        return $"{quantity:N0} عدد";
    }
}