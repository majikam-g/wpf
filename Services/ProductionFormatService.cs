using ChanelManagement.Class;
using ChanelManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace ChanelManagement.Services;

/// <summary>
/// عملیات مدیریت قالب‌های تولید
/// </summary>
public sealed class ProductionFormatService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public ProductionFormatService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<ProductionFormat>> GetAllAsync(string searchText = "", CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.ProductionFormats.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x => x.Title.Contains(term));
        }

        return await query.OrderBy(x => x.Title).ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(int? id, string title, string quantityUnit, bool isActive,
        CancellationToken cancellationToken = default)
    {
        title = title.Trim();
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("عنوان قالب را وارد کنید.");
        if (quantityUnit is not ("Count" or "Minute"))
            throw new ArgumentException("واحد مقدار معتبر نیست.");

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        bool duplicate = await db.ProductionFormats.AnyAsync(
            x => x.Title == title && (!id.HasValue || x.Id != id.Value), cancellationToken);
        if (duplicate)
            throw new InvalidOperationException("این عنوان قبلاً ثبت شده است.");

        bool isNew = !id.HasValue;
        ProductionFormat format;
        if (id.HasValue)
        {
            format = await db.ProductionFormats.FirstOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
                ?? throw new InvalidOperationException("قالب موردنظر پیدا نشد.");
        }
        else
        {
            format = new ProductionFormat();
            db.ProductionFormats.Add(format);
        }

        format.Title = title;
        format.QuantityUnit = quantityUnit;
        format.IsActive = isActive;
        await db.SaveChangesAsync(cancellationToken);

        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.ProductionFormat,
            EntityId = format.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"قالب تولید «{format.Title}»",
            ActivityDate = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}