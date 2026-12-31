using ChanelManagement.Class;
using ChanelManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace ChanelManagement.Services;

/// <summary>
/// عملیات خواندن و ذخیره‌سازی اطلاعات شعب
/// </summary>
public sealed class BranchService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public BranchService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<Branch>> GetBranchesAsync(
        string searchText = "",
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.Branches.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            query = query.Where(x => x.Title.Contains(term));
        }

        return await query
            .OrderBy(x => x.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveBranchAsync(
        int? branchId,
        string title,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        title = title.Trim();

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("نام شعبه را وارد کنید.", nameof(title));

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        bool duplicate = await db.Branches.AnyAsync(
            x => x.Title == title && (!branchId.HasValue || x.Id != branchId.Value),
            cancellationToken);

        if (duplicate)
            throw new InvalidOperationException("این نام شعبه قبلاً ثبت شده است.");

        bool isNew = !branchId.HasValue;
        Branch branch;

        if (branchId.HasValue)
        {
            branch = await db.Branches.FirstOrDefaultAsync(
                x => x.Id == branchId.Value,
                cancellationToken)
                ?? throw new InvalidOperationException("شعبه موردنظر پیدا نشد.");
        }
        else
        {
            branch = new Branch();
            db.Branches.Add(branch);
        }

        branch.Title = title;
        branch.IsActive = isActive;

        await db.SaveChangesAsync(cancellationToken);

        // ثبت رویداد در همان تراکنش ذخیره‌سازی شعبه
        db.ActivityLogs.Add(new ActivityLog
        {
            EntityType = ActivityEntityTypes.Branch,
            EntityId = branch.Id,
            ActionType = isNew ? ActivityActionTypes.Create : ActivityActionTypes.Update,
            Description = $"شعبه «{branch.Title}»",
            ActivityDate = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
