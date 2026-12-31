using ChanelManagement.Class;
using ChanelManagement.Data;
using ChanelManagement.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace ChanelManagement.Services;

/// <summary>
/// عملیات فهرست، دریافت اطلاعات پایه و ذخیره تولیدات
/// </summary>
public sealed class ProductionService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public ProductionService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<ProductionListItem>> GetProductionsAsync(
        string searchText = "", CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Productions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x =>
                x.Code.Contains(term) ||
                x.Title.Contains(term) ||
                x.Producer.FullName.Contains(term) ||
                x.ProductionFormat.Title.Contains(term) ||
                (x.Content != null && x.Content.Title.Contains(term)) ||
                (x.ProductionCollection != null && x.ProductionCollection.Title.Contains(term)) ||
                x.Description.Contains(term) ||
                (x.PrimaryTopic != null && x.PrimaryTopic.Title.Contains(term)) ||
                (x.SecondaryTopic != null && x.SecondaryTopic.Title.Contains(term)));
        }

        var rows = await query.OrderByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.Title,
                ContentTitle = x.Content == null ? "مستقل از محتوا" : x.Content.Title,
                CollectionTitle = x.ProductionCollection == null ? "-" : x.ProductionCollection.Title,
                ProducerName = x.Producer.FullName,
                x.DeliveryDate,
                x.ProductionDate,
                FormatTitle = x.ProductionFormat.Title,
                QuantityUnit = x.ProductionFormat.QuantityUnit,
                x.Quantity,
                PrimaryTopicTitle = x.PrimaryTopic == null ? "" : x.PrimaryTopic.Title,
                SecondaryTopicTitle = x.SecondaryTopic == null ? "" : x.SecondaryTopic.Title,
                x.Description,
                x.StoragePath
            }).ToListAsync(cancellationToken);

        // قالب‌بندی تاریخ و مقدار پس از دریافت داده‌ها انجام می‌شود تا به ترجمه SQL وابسته نباشد.
        return rows.Select(x => new ProductionListItem
        {
            Id = x.Id,
            Code = x.Code,
            Title = x.Title,
            ContentTitle = x.ContentTitle,
            CollectionTitle = x.CollectionTitle,
            ProducerName = x.ProducerName,
            DeliveryDate = x.DeliveryDate.ToString("yyyy/MM/dd"),
            ProductionDate = x.ProductionDate?.ToString("yyyy/MM/dd") ?? "-",
            FormatTitle = x.FormatTitle,
            Quantity = x.Quantity,
            QuantityText = x.QuantityUnit == "Minute"
                ? ((int)x.Quantity / 60).ToString() + ":" + ((int)x.Quantity % 60).ToString("00")
                : x.Quantity.ToString(),
            PrimaryTopicTitle = x.PrimaryTopicTitle,
            SecondaryTopicTitle = x.SecondaryTopicTitle,
            Description = x.Description,
            StoragePath = x.StoragePath
        }).ToList();
    }

    public async Task<Production?> GetProductionAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Productions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<List<Content>> GetContentsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Contents.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
    }

    public async Task<List<Producer>> GetProducersAsync(int? currentId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Producers.AsNoTracking()
            .Where(x => x.IsActive || (currentId.HasValue && x.Id == currentId.Value))
            .OrderBy(x => x.FullName).ToListAsync(cancellationToken);
    }

    public async Task<List<ProductionFormat>> GetFormatsAsync(int? currentId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.ProductionFormats.AsNoTracking()
            .Where(x => x.IsActive || (currentId.HasValue && x.Id == currentId.Value))
            .OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task<List<Branch>> GetBranchesAsync(int? currentId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Branches.AsNoTracking()
            .Where(x => x.IsActive || (currentId.HasValue && x.Id == currentId.Value))
            .OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task<List<Topic>> GetTopicsAsync(int? primaryId = null, int? secondaryId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Topics.AsNoTracking()
            .Where(x => x.IsActive || x.Id == primaryId || x.Id == secondaryId)
            .OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task<List<ProductionCollection>> GetCollectionsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.ProductionCollections.AsNoTracking().OrderBy(x => x.Title).ToListAsync(cancellationToken);
    }

    public async Task<string> GetStoragePathAsync(int producerId, string code, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var producer = await db.Producers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == producerId, cancellationToken)
            ?? throw new InvalidOperationException("تولیدکننده انتخاب‌شده پیدا نشد.");
        var settings = await db.AppSettings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1, cancellationToken)
            ?? throw new InvalidOperationException("تنظیمات برنامه پیدا نشد.");
        string producerFolder = !string.IsNullOrWhiteSpace(producer.FolderPath)
            ? producer.FolderPath
            : Path.Combine(settings.ProductionRootPath, SanitizeFolderName(producer.FullName));
        return Path.Combine(producerFolder, code);
    }

    public async Task<string> GetNextCodeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var settings = await db.AppSettings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1, cancellationToken)
            ?? throw new InvalidOperationException("تنظیمات شماره‌گذاری تولیدات پیدا نشد.");
        int number = settings.NextProductionNumber;
        string code;
        do
        {
            code = "20" + number;
            number = checked(number + 1);
        } while (await db.Productions.AnyAsync(x => x.Code == code, cancellationToken));
        return code;
    }

    public async Task SaveAsync(int? id, int? contentId, int? collectionId, string title,
        string description, string notes, int producerId, int formatId, int branchId,
        int primaryTopicId, int? secondaryTopicId, bool useContentTopics,
        DateTime deliveryDate, DateTime? productionDate, decimal quantity,
        bool hasLogoFile, bool hasNoLogoFile, CancellationToken cancellationToken = default)
    {
        title = (title ?? string.Empty).Trim();
        description = (description ?? string.Empty).Trim();
        notes = (notes ?? string.Empty).Trim();

        if (title.Length == 0) throw new ArgumentException("عنوان تولید را وارد کنید.");
        if (title.Length > 300) throw new ArgumentException("عنوان تولید نباید بیشتر از ۳۰۰ نویسه باشد.");
        if (quantity < 0) throw new ArgumentException("مقدار تولید نمی‌تواند منفی باشد.");
        if (productionDate.HasValue &&
            DateOnly.FromDateTime(deliveryDate) > DateOnly.FromDateTime(productionDate.Value))
            throw new ArgumentException("تاریخ تحویل به تولیدکننده نباید بعد از تاریخ تولید باشد.");
        if (contentId.HasValue && collectionId.HasValue)
            throw new InvalidOperationException("تولید مبتنی بر محتوا نمی‌تواند هم‌زمان عضو یک مجموعه مستقل باشد.");
        if (primaryTopicId <= 0) throw new InvalidOperationException("موضوع اول را انتخاب کنید.");
        TopicService.ValidateDistinctSelection(primaryTopicId, secondaryTopicId);

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var producer = await db.Producers.FirstOrDefaultAsync(x => x.Id == producerId, cancellationToken)
            ?? throw new InvalidOperationException("تولیدکننده انتخاب‌شده پیدا نشد.");
        var format = await db.ProductionFormats.FirstOrDefaultAsync(x => x.Id == formatId, cancellationToken)
            ?? throw new InvalidOperationException("قالب تولید انتخاب‌شده پیدا نشد.");
        var branch = await db.Branches.FirstOrDefaultAsync(x => x.Id == branchId, cancellationToken)
            ?? throw new InvalidOperationException("شعبه انتخاب‌شده پیدا نشد.");

        Production? production = null;
        bool isNew = !id.HasValue;
        if (id.HasValue)
        {
            production = await db.Productions.FirstOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
                ?? throw new InvalidOperationException("تولید موردنظر پیدا نشد.");
            if (production.ProducerId != producerId)
                throw new InvalidOperationException("برای تغییر تولیدکننده ابتدا باید انتقال امن پوشه تولید پیاده‌سازی شود.");
            bool pending = await db.FolderTransfers.AnyAsync(x => x.ProductionId == production.Id && x.Status != "Completed", cancellationToken);
            if (pending) throw new InvalidOperationException("برای این تولید انتقال پوشه ناتمام وجود دارد.");
        }
        else
        {
            if (!producer.IsActive) throw new InvalidOperationException("تولیدکننده انتخاب‌شده غیرفعال است.");
            if (!format.IsActive) throw new InvalidOperationException("قالب تولید انتخاب‌شده غیرفعال است.");
            if (!branch.IsActive) throw new InvalidOperationException("شعبه انتخاب‌شده غیرفعال است.");
            production = new Production();
            db.Productions.Add(production);
        }

        Content? content = null;
        if (contentId.HasValue)
        {
            content = await db.Contents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == contentId.Value, cancellationToken)
                ?? throw new InvalidOperationException("محتوای انتخاب‌شده پیدا نشد.");
            if (useContentTopics)
            {
                primaryTopicId = content.PrimaryTopicId;
                secondaryTopicId = content.SecondaryTopicId;
            }
        }
        else
        {
            collectionId = collectionId.HasValue && collectionId.Value > 0 ? collectionId : null;
            if (collectionId.HasValue &&
                !await db.ProductionCollections.AnyAsync(x => x.Id == collectionId.Value, cancellationToken))
                throw new InvalidOperationException("مجموعه انتخاب‌شده معتبر نیست.");
        }

        var primaryTopic = await db.Topics.FirstOrDefaultAsync(x => x.Id == primaryTopicId, cancellationToken)
            ?? throw new InvalidOperationException("موضوع اول انتخاب‌شده پیدا نشد.");
        if (!primaryTopic.IsActive && (isNew || production!.PrimaryTopicId != primaryTopicId))
            throw new InvalidOperationException("موضوع اول غیرفعال است.");
        if (secondaryTopicId.HasValue)
        {
            var secondary = await db.Topics.FirstOrDefaultAsync(x => x.Id == secondaryTopicId.Value, cancellationToken)
                ?? throw new InvalidOperationException("موضوع دوم انتخاب‌شده پیدا نشد.");
            if (!secondary.IsActive && (isNew || production!.SecondaryTopicId != secondaryTopicId))
                throw new InvalidOperationException("موضوع دوم غیرفعال است.");
        }

        var settings = await db.AppSettings.FirstOrDefaultAsync(x => x.Id == 1, cancellationToken)
            ?? throw new InvalidOperationException("تنظیمات برنامه پیدا نشد.");

        if (isNew)
        {
            string code;
            do
            {
                code = "20" + settings.NextProductionNumber;
                settings.NextProductionNumber = checked(settings.NextProductionNumber + 1);
            } while (await db.Productions.AnyAsync(x => x.Code == code, cancellationToken));
            production!.Code = code;
        }

        string producerFolder = !string.IsNullOrWhiteSpace(producer.FolderPath)
            ? producer.FolderPath
            : Path.Combine(settings.ProductionRootPath, SanitizeFolderName(producer.FullName));
        producer.FolderPath = producerFolder;

        production!.ContentId = contentId;
        production.ProductionCollectionId = collectionId;
        production.Title = title;
        production.Description = description;
        production.Notes = notes;
        production.ProducerId = producerId;
        production.ProductionFormatId = formatId;
        production.BranchId = branchId;
        production.PrimaryTopicId = primaryTopicId;
        production.SecondaryTopicId = secondaryTopicId;
        production.DeliveryDate = DateOnly.FromDateTime(deliveryDate);
        production.ProductionDate = productionDate.HasValue ? DateOnly.FromDateTime(productionDate.Value) : null;
        production.Quantity = quantity;
        production.HasLogoFile = hasLogoFile;
        production.HasNoLogoFile = hasNoLogoFile;

        if (isNew || string.IsNullOrWhiteSpace(production.StoragePath))
            production.StoragePath = Path.Combine(producerFolder, production.Code);

        await db.SaveChangesAsync(cancellationToken);
        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.Production,
            EntityId = production.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"تولید با کد «{production.Code}»",
            ActivityDate = DateTime.Now
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<int> CreateCollectionAsync(string title, CancellationToken cancellationToken = default)
    {
        title = (title ?? string.Empty).Trim();
        if (title.Length == 0) throw new ArgumentException("نام مجموعه را وارد کنید.");
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        bool exists = await db.ProductionCollections.AnyAsync(x => x.Title == title, cancellationToken);
        if (exists) throw new InvalidOperationException("مجموعه‌ای با این نام قبلاً ثبت شده است.");
        var collection = new ProductionCollection { Title = title };
        db.ProductionCollections.Add(collection);
        await db.SaveChangesAsync(cancellationToken);
        return collection.Id;
    }

    private static string SanitizeFolderName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(value.Select(c => invalid.Contains(c) ? '_' : c)).Trim();
    }
}
