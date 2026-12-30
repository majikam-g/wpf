using System.IO;
using ChanelManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace ChanelManagement.Services;

public sealed class DatabaseConnectionService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public DatabaseConnectionService(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <summary>
    /// بررسی وجود فایل دیتابیس و امکان برقراری اتصال به SQLite
    /// </summary>
    public async Task<bool> CanConnectAsync(
        CancellationToken cancellationToken = default)
    {
        // جلوگیری از ایجاد تصادفی یک دیتابیس خالی
        if (!File.Exists(AppDbContext.DatabasePath))
            return false;

        try
        {
            // ساخت Context مستقل برای بررسی اتصال
            await using var dbContext =
                await _contextFactory.CreateDbContextAsync(cancellationToken);

            // بررسی امکان اتصال به دیتابیس
            return await dbContext.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            // در صورت بروز خطای اتصال، نتیجه ناموفق خواهد بود
            return false;
        }
    }
}