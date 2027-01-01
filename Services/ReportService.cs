using ChanelManagement.Class;
using ChanelManagement.Data;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Globalization;

namespace ChanelManagement.Services;

public sealed class ReportFilter
{
    public int? PrimaryTopicId { get; set; }
    public int? SecondaryTopicId { get; set; }
    public int? ProducerId { get; set; }
    public int? ContentProducerId { get; set; }
    public int? BranchId { get; set; }
    public int? FormatId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public bool OnlySupplied { get; set; }
    public bool UseProductionDate { get; set; } = true;
}

public sealed class ReportFilterItem
{
    public int? Id { get; set; }
    public string Title { get; set; } = string.Empty;
}

public static class ReportTypes
{
    public const string Contents = "محتوا";
    public const string Productions = "تولید";
    public const string Publications = "انتشار";
    public const string ContentProducers = "تهیه‌کنندگان محتوا";
    public const string Producers = "تولیدکنندگان";
    public const string Topics = "موضوعات";
    public const string ProductionFormats = "قالب تولید";
    public const string PublicationFormats = "قالب انتشار";

    public static readonly string[] All =
    {
        Contents, Productions, Publications, ContentProducers,
        Producers, Topics, ProductionFormats, PublicationFormats
    };
}

/// <summary>
/// تهیه گزارش‌ها بر اساس ساختار فعلی دیتابیس و فیلترهای مشترک
/// </summary>
public sealed class ReportService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public ReportService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<ReportFilterItem>> GetTopicsAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var rows = await db.Topics.AsNoTracking().OrderBy(x => x.Title)
            .Select(x => new ReportFilterItem { Id = x.Id, Title = x.Title + (x.IsActive ? "" : " (غیرفعال)") })
            .ToListAsync(ct);
        rows.Insert(0, new ReportFilterItem { Title = "همه موضوعات" });
        return rows;
    }

    public async Task<List<ReportFilterItem>> GetProducersAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var rows = await db.Producers.AsNoTracking().OrderBy(x => x.FullName)
            .Select(x => new ReportFilterItem { Id = x.Id, Title = x.FullName })
            .ToListAsync(ct);
        rows.Insert(0, new ReportFilterItem { Title = "همه تولیدکنندگان" });
        return rows;
    }

    public async Task<List<ReportFilterItem>> GetContentProducersAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var rows = await db.ContentProducers.AsNoTracking().OrderBy(x => x.FullName)
            .Select(x => new ReportFilterItem { Id = x.Id, Title = x.FullName })
            .ToListAsync(ct);
        rows.Insert(0, new ReportFilterItem { Title = "همه تهیه‌کنندگان محتوا" });
        return rows;
    }

    public async Task<List<ReportFilterItem>> GetBranchesAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var rows = await db.Branches.AsNoTracking().OrderBy(x => x.Title)
            .Select(x => new ReportFilterItem { Id = x.Id, Title = x.Title })
            .ToListAsync(ct);
        rows.Insert(0, new ReportFilterItem { Title = "همه شعبه‌ها" });
        return rows;
    }

    public async Task<List<ReportFilterItem>> GetFormatsAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var rows = await db.ProductionFormats.AsNoTracking().OrderBy(x => x.Title)
            .Select(x => new ReportFilterItem { Id = x.Id, Title = x.Title })
            .ToListAsync(ct);
        rows.Insert(0, new ReportFilterItem { Title = "همه قالب‌ها" });
        return rows;
    }

    public async Task<DataTable> GetReportAsync(string reportType, ReportFilter filter, CancellationToken ct = default)
    {
        if (filter.FromDate.HasValue && filter.ToDate.HasValue && filter.FromDate > filter.ToDate)
            throw new ArgumentException("تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.");

        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        return reportType switch
        {
            ReportTypes.Contents => await ContentsAsync(db, filter, ct),
            ReportTypes.Productions => await ProductionsAsync(db, filter, ct),
            ReportTypes.Publications => await PublicationsAsync(db, filter, ct),
            ReportTypes.ContentProducers => await ContentProducersReportAsync(db, filter, ct),
            ReportTypes.Producers => await ProducersReportAsync(db, filter, ct),
            ReportTypes.Topics => await TopicsReportAsync(db, filter, ct),
            ReportTypes.ProductionFormats => await ProductionFormatsReportAsync(db, filter, ct),
            ReportTypes.PublicationFormats => await PublicationFormatsReportAsync(db, filter, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(reportType), "نوع گزارش معتبر نیست.")
        };
    }

    private static IQueryable<Content> FilterContents(IQueryable<Content> q, ReportFilter f)
    {
        if (f.FromDate.HasValue) q = q.Where(x => x.ContentDate >= f.FromDate.Value);
        if (f.ToDate.HasValue) q = q.Where(x => x.ContentDate <= f.ToDate.Value);
        if (f.ContentProducerId.HasValue) q = q.Where(x => x.ContentProducerId == f.ContentProducerId.Value);
        if (f.PrimaryTopicId.HasValue) q = q.Where(x => x.PrimaryTopicId == f.PrimaryTopicId.Value);
        if (f.SecondaryTopicId.HasValue) q = q.Where(x => x.SecondaryTopicId == f.SecondaryTopicId.Value);
        return q;
    }

    private static IQueryable<Production> FilterProductions(IQueryable<Production> q, ReportFilter f)
    {
        if (f.UseProductionDate)
        {
            if (f.FromDate.HasValue) q = q.Where(x => x.ProductionDate.HasValue && x.ProductionDate.Value >= f.FromDate.Value);
            if (f.ToDate.HasValue) q = q.Where(x => x.ProductionDate.HasValue && x.ProductionDate.Value <= f.ToDate.Value);
        }
        else
        {
            if (f.FromDate.HasValue) q = q.Where(x => x.DeliveryDate >= f.FromDate.Value);
            if (f.ToDate.HasValue) q = q.Where(x => x.DeliveryDate <= f.ToDate.Value);
        }

        if (f.ProducerId.HasValue) q = q.Where(x => x.ProducerId == f.ProducerId.Value);
        if (f.BranchId.HasValue) q = q.Where(x => x.BranchId == f.BranchId.Value);
        if (f.FormatId.HasValue) q = q.Where(x => x.ProductionFormatId == f.FormatId.Value);
        if (f.PrimaryTopicId.HasValue) q = q.Where(x =>
            (x.ContentId.HasValue ? x.Content!.PrimaryTopicId : x.PrimaryTopicId) == f.PrimaryTopicId.Value);
        if (f.SecondaryTopicId.HasValue) q = q.Where(x =>
            (x.ContentId.HasValue ? x.Content!.SecondaryTopicId : x.SecondaryTopicId) == f.SecondaryTopicId.Value);
        return q;
    }

    private static IQueryable<Publication> FilterPublications(IQueryable<Publication> q, ReportFilter f)
    {
        if (f.FromDate.HasValue) q = q.Where(x => x.PublicationDate >= f.FromDate.Value);
        if (f.ToDate.HasValue) q = q.Where(x => x.PublicationDate <= f.ToDate.Value);

        if (f.OnlySupplied) q = q.Where(x => !x.ProductionId.HasValue);
        if (f.ProducerId.HasValue && !f.OnlySupplied)
            q = q.Where(x => x.ProductionId.HasValue && x.Production!.ProducerId == f.ProducerId.Value);
        if (f.BranchId.HasValue && !f.OnlySupplied)
            q = q.Where(x => x.ProductionId.HasValue && x.Production!.BranchId == f.BranchId.Value);
        if (f.FormatId.HasValue)
            q = q.Where(x => x.ProductionId.HasValue
                ? x.Production!.ProductionFormatId == f.FormatId.Value
                : x.ProductionFormatId == f.FormatId.Value);
        if (f.PrimaryTopicId.HasValue)
            q = q.Where(x => x.ProductionId.HasValue
                ? (x.Production!.ContentId.HasValue
                    ? x.Production.Content!.PrimaryTopicId == f.PrimaryTopicId.Value
                    : x.Production.PrimaryTopicId == f.PrimaryTopicId.Value)
                : x.PrimaryTopicId == f.PrimaryTopicId.Value);
        if (f.SecondaryTopicId.HasValue)
            q = q.Where(x => x.ProductionId.HasValue
                ? (x.Production!.ContentId.HasValue
                    ? x.Production.Content!.SecondaryTopicId == f.SecondaryTopicId.Value
                    : x.Production.SecondaryTopicId == f.SecondaryTopicId.Value)
                : x.SecondaryTopicId == f.SecondaryTopicId.Value);
        return q;
    }

    private static async Task<DataTable> ContentsAsync(AppDbContext db, ReportFilter f, CancellationToken ct)
    {
        var rows = await FilterContents(db.Contents.AsNoTracking(), f)
            .OrderByDescending(x => x.ContentDate).ThenByDescending(x => x.Id)
            .Select(x => new { x.Code, x.ContentDate, x.Title, Producer = x.ContentProducer.FullName,
                Primary = x.PrimaryTopic.Title, Secondary = x.SecondaryTopic == null ? "" : x.SecondaryTopic.Title,
                x.Description })
            .ToListAsync(ct);
        var t = Table("کد محتوا", "تاریخ", "عنوان", "تهیه‌کننده محتوا", "موضوع اول", "موضوع دوم", "شرح");
        foreach (var x in rows) t.Rows.Add(x.Code, Date(x.ContentDate), x.Title, x.Producer, x.Primary, x.Secondary, x.Description);
        return t;
    }

    private static async Task<DataTable> ProductionsAsync(AppDbContext db, ReportFilter f, CancellationToken ct)
    {
        var rows = await FilterProductions(db.Productions.AsNoTracking(), f)
            .OrderByDescending(x => x.ProductionDate).ThenByDescending(x => x.DeliveryDate)
            .Select(x => new { x.Code, x.Title, Producer = x.Producer.FullName, Branch = x.Branch.Title,
                Primary = x.ContentId.HasValue ? x.Content!.PrimaryTopic.Title : (x.PrimaryTopic == null ? "" : x.PrimaryTopic.Title),
                Secondary = x.ContentId.HasValue ? (x.Content!.SecondaryTopic == null ? "" : x.Content.SecondaryTopic.Title) : (x.SecondaryTopic == null ? "" : x.SecondaryTopic.Title),
                Format = x.ProductionFormat.Title, Unit = x.ProductionFormat.QuantityUnit, x.Quantity,
                x.DeliveryDate, x.ProductionDate, Source = x.ContentId.HasValue ? x.Content!.Title : "مستقل از محتوا",
                x.Description, x.Notes, x.HasLogoFile, x.HasNoLogoFile })
            .ToListAsync(ct);
        var t = Table("کد تولید", "عنوان", "منبع", "تولیدکننده", "شعبه", "موضوع اول", "موضوع دوم", "قالب", "مقدار", "تاریخ تحویل", "تاریخ تولید", "وضعیت", "فایل لوگو", "فایل بدون لوگو", "شرح", "یادداشت");
        foreach (var x in rows) t.Rows.Add(x.Code, x.Title, x.Source, x.Producer, x.Branch, x.Primary, x.Secondary, x.Format,
            Quantity(x.Quantity, x.Unit), Date(x.DeliveryDate), x.ProductionDate.HasValue ? Date(x.ProductionDate.Value) : "",
            x.ProductionDate.HasValue ? "تکمیل‌شده" : "در حال انجام", YesNo(x.HasLogoFile), YesNo(x.HasNoLogoFile), x.Description, x.Notes);
        return t;
    }

    private static async Task<DataTable> PublicationsAsync(AppDbContext db, ReportFilter f, CancellationToken ct)
    {
        var rows = await FilterPublications(db.Publications.AsNoTracking(), f)
            .OrderByDescending(x => x.PublicationDate).ThenByDescending(x => x.Id)
            .Select(x => new { x.Code, x.PublicationDate, x.Title,
                Source = x.ProductionId.HasValue ? "تولید خودمان" : "اثر تأمینی",
                Producer = x.ProductionId.HasValue ? x.Production!.Producer.FullName : "",
                Primary = x.ProductionId.HasValue
                    ? (x.Production!.ContentId.HasValue ? x.Production.Content!.PrimaryTopic.Title : (x.Production.PrimaryTopic == null ? "" : x.Production.PrimaryTopic.Title))
                    : (x.PrimaryTopic == null ? "" : x.PrimaryTopic.Title),
                Secondary = x.ProductionId.HasValue
                    ? (x.Production!.ContentId.HasValue ? (x.Production.Content!.SecondaryTopic == null ? "" : x.Production.Content.SecondaryTopic.Title) : (x.Production.SecondaryTopic == null ? "" : x.Production.SecondaryTopic.Title))
                    : (x.SecondaryTopic == null ? "" : x.SecondaryTopic.Title),
                Format = x.ProductionId.HasValue ? x.Production!.ProductionFormat.Title : (x.ProductionFormat == null ? "" : x.ProductionFormat.Title),
                Unit = x.ProductionId.HasValue ? x.Production!.ProductionFormat.QuantityUnit : (x.ProductionFormat == null ? "" : x.ProductionFormat.QuantityUnit),
                Amount = x.ProductionId.HasValue ? x.Production!.Quantity : (x.Quantity ?? 0),
                x.Link, x.Description })
            .ToListAsync(ct);
        var t = Table("کد انتشار", "تاریخ انتشار", "عنوان", "نوع منبع", "تولیدکننده", "موضوع اول", "موضوع دوم", "قالب", "مقدار", "لینک", "شرح");
        foreach (var x in rows) t.Rows.Add(x.Code, Date(x.PublicationDate), x.Title, x.Source, x.Producer, x.Primary, x.Secondary,
            x.Format, string.IsNullOrEmpty(x.Unit) ? "" : Quantity(x.Amount, x.Unit), x.Link, x.Description);
        return t;
    }

    private static async Task<DataTable> ContentProducersReportAsync(AppDbContext db, ReportFilter f, CancellationToken ct)
    {
        var rows = await FilterContents(db.Contents.AsNoTracking(), f)
            .OrderBy(x => x.ContentProducer.FullName).ThenByDescending(x => x.ContentDate)
            .Select(x => new { Producer = x.ContentProducer.FullName, x.Code, x.Title, x.ContentDate,
                Primary = x.PrimaryTopic.Title, Secondary = x.SecondaryTopic == null ? "" : x.SecondaryTopic.Title })
            .ToListAsync(ct);
        var t = Table("تهیه‌کننده محتوا", "کد محتوا", "عنوان", "موضوع اول", "موضوع دوم", "تاریخ");
        foreach (var x in rows) t.Rows.Add(x.Producer, x.Code, x.Title, x.Primary, x.Secondary, Date(x.ContentDate));
        return t;
    }

    private static async Task<DataTable> ProducersReportAsync(AppDbContext db, ReportFilter f, CancellationToken ct)
    {
        var rows = await FilterProductions(db.Productions.AsNoTracking(), f)
            .OrderBy(x => x.Producer.FullName).ThenByDescending(x => x.ProductionDate)
            .Select(x => new { Producer = x.Producer.FullName, x.Code, x.Title, Branch = x.Branch.Title,
                Format = x.ProductionFormat.Title, Unit = x.ProductionFormat.QuantityUnit, x.Quantity,
                x.DeliveryDate, x.ProductionDate, x.PrimaryTopicId, x.SecondaryTopicId,
                Primary = x.ContentId.HasValue ? x.Content!.PrimaryTopic.Title : (x.PrimaryTopic == null ? "" : x.PrimaryTopic.Title),
                Secondary = x.ContentId.HasValue ? (x.Content!.SecondaryTopic == null ? "" : x.Content.SecondaryTopic.Title) : (x.SecondaryTopic == null ? "" : x.SecondaryTopic.Title) })
            .ToListAsync(ct);
        var t = Table("تولیدکننده", "کد تولید", "عنوان", "شعبه", "موضوع اول", "موضوع دوم", "قالب", "مقدار", "تاریخ تحویل", "تاریخ تولید", "وضعیت");
        foreach (var x in rows) t.Rows.Add(x.Producer, x.Code, x.Title, x.Branch, x.Primary, x.Secondary, x.Format,
            Quantity(x.Quantity, x.Unit), Date(x.DeliveryDate), x.ProductionDate.HasValue ? Date(x.ProductionDate.Value) : "",
            x.ProductionDate.HasValue ? "تکمیل‌شده" : "در حال انجام");
        return t;
    }

    private static async Task<DataTable> TopicsReportAsync(AppDbContext db, ReportFilter f, CancellationToken ct)
    {
        var topics = await db.Topics.AsNoTracking()
            .Where(x => !f.PrimaryTopicId.HasValue || x.Id == f.PrimaryTopicId.Value)
            .OrderBy(x => x.Title).Select(x => new { x.Id, x.Title }).ToListAsync(ct);
        var t = Table("موضوع", "جایگاه", "تعداد محتوا", "تعداد تولید", "تعداد انتشار");
        foreach (var topic in topics)
        {
            int primaryContents = await FilterContents(db.Contents.AsNoTracking(), f)
                .CountAsync(x => x.PrimaryTopicId == topic.Id, ct);
            int primaryProductions = await FilterProductions(db.Productions.AsNoTracking(), f)
                .CountAsync(x => (x.ContentId.HasValue ? x.Content!.PrimaryTopicId : x.PrimaryTopicId) == topic.Id, ct);
            int primaryPublications = await FilterPublications(db.Publications.AsNoTracking(), f)
                .CountAsync(x => x.ProductionId.HasValue
                    ? (x.Production!.ContentId.HasValue ? x.Production.Content!.PrimaryTopicId : x.Production.PrimaryTopicId) == topic.Id
                    : x.PrimaryTopicId == topic.Id, ct);
            int secondaryContents = await FilterContents(db.Contents.AsNoTracking(), f)
                .CountAsync(x => x.SecondaryTopicId == topic.Id, ct);
            int secondaryProductions = await FilterProductions(db.Productions.AsNoTracking(), f)
                .CountAsync(x => (x.ContentId.HasValue ? x.Content!.SecondaryTopicId : x.SecondaryTopicId) == topic.Id, ct);
            int secondaryPublications = await FilterPublications(db.Publications.AsNoTracking(), f)
                .CountAsync(x => x.ProductionId.HasValue
                    ? (x.Production!.ContentId.HasValue ? x.Production.Content!.SecondaryTopicId : x.Production.SecondaryTopicId) == topic.Id
                    : x.SecondaryTopicId == topic.Id, ct);
            t.Rows.Add(topic.Title, "موضوع اول", primaryContents, primaryProductions, primaryPublications);
            t.Rows.Add(topic.Title, "موضوع دوم", secondaryContents, secondaryProductions, secondaryPublications);
        }
        return t;
    }

    private static async Task<DataTable> ProductionFormatsReportAsync(AppDbContext db, ReportFilter f, CancellationToken ct)
    {
        var formats = await db.ProductionFormats.AsNoTracking()
            .Where(x => !f.FormatId.HasValue || x.Id == f.FormatId.Value)
            .OrderBy(x => x.Title).Select(x => new { x.Id, x.Title, x.QuantityUnit }).ToListAsync(ct);
        var t = Table("قالب تولید", "واحد", "تعداد تولید", "مجموع مقدار", "تعداد تکمیل‌شده", "تعداد در حال انجام");
        foreach (var format in formats)
        {
            var q = FilterProductions(db.Productions.AsNoTracking(), f).Where(x => x.ProductionFormatId == format.Id);
            int count = await q.CountAsync(ct);
            decimal amount = await q.Select(x => (decimal?)x.Quantity).SumAsync(ct) ?? 0;
            int completed = await q.CountAsync(x => x.ProductionDate.HasValue, ct);
            t.Rows.Add(format.Title, UnitText(format.QuantityUnit), count, Quantity(amount, format.QuantityUnit), completed, count - completed);
        }
        return t;
    }

    private static async Task<DataTable> PublicationFormatsReportAsync(AppDbContext db, ReportFilter f, CancellationToken ct)
    {
        var formats = await db.ProductionFormats.AsNoTracking()
            .Where(x => !f.FormatId.HasValue || x.Id == f.FormatId.Value)
            .OrderBy(x => x.Title).Select(x => new { x.Id, x.Title, x.QuantityUnit }).ToListAsync(ct);
        var t = Table("قالب انتشار", "واحد", "تعداد انتشار تولید خودمان", "تعداد آثار تأمینی", "کل انتشار", "مجموع مقدار");
        foreach (var format in formats)
        {
            var q = FilterPublications(db.Publications.AsNoTracking(), f).Where(x =>
                x.ProductionId.HasValue
                    ? x.Production!.ProductionFormatId == format.Id
                    : x.ProductionFormatId == format.Id);
            int own = await q.CountAsync(x => x.ProductionId.HasValue, ct);
            int supplied = await q.CountAsync(x => !x.ProductionId.HasValue, ct);
            decimal amount = await q.Select(x => (decimal?)(x.ProductionId.HasValue
                ? x.Production!.Quantity : (x.Quantity ?? 0))).SumAsync(ct) ?? 0;
            t.Rows.Add(format.Title, UnitText(format.QuantityUnit), own, supplied, own + supplied, Quantity(amount, format.QuantityUnit));
        }
        return t;
    }

    private static DataTable Table(params string[] columns)
    {
        var table = new DataTable();
        foreach (string column in columns) table.Columns.Add(column, typeof(string));
        return table;
    }

    private static string Date(DateOnly value) => value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
    private static string YesNo(bool value) => value ? "دارد" : "ندارد";
    private static string UnitText(string unit) => unit == "Minute" ? "دقیقه/ثانیه" : "عدد";
    private static string Quantity(decimal value, string unit)
    {
        if (unit == "Minute")
        {
            int seconds = decimal.ToInt32(decimal.Round(value, 0, MidpointRounding.AwayFromZero));
            return $"{seconds / 60}:{seconds % 60:00}";
        }
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
