using ChanelManagement.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace ChanelManagement.Services;

/// <summary>
/// تهیه نسخه پشتیبان و بازیابی امن دیتابیس SQLite
/// </summary>
public sealed class DatabaseBackupService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public DatabaseBackupService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<string> CreateBackupAsync(CancellationToken cancellationToken = default)
    {
        string backupFolder;
        await using (var db = await _contextFactory.CreateDbContextAsync(cancellationToken))
        {
            backupFolder = await db.AppSettings.AsNoTracking()
                .Where(x => x.Id == 1)
                .Select(x => x.BackupFolderPath)
                .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(backupFolder) || !Directory.Exists(backupFolder))
            throw new InvalidOperationException("مسیر پشتیبان‌گیری تنظیم نشده یا در دسترس نیست.");

        return CreateBackupFile(backupFolder);
    }

    public async Task<string> RestoreBackupAsync(string selectedBackupPath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(selectedBackupPath))
            throw new FileNotFoundException("فایل پشتیبان پیدا نشد.", selectedBackupPath);

        string backupFolder;
        await using (var db = await _contextFactory.CreateDbContextAsync(cancellationToken))
        {
            backupFolder = await db.AppSettings.AsNoTracking()
                .Where(x => x.Id == 1)
                .Select(x => x.BackupFolderPath)
                .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(backupFolder) || !Directory.Exists(backupFolder))
            throw new InvalidOperationException("برای تهیه نسخه اضطراری، ابتدا مسیر پشتیبان‌گیری را در تنظیمات ذخیره کنید.");

        ValidateBackup(selectedBackupPath);

        // پیش از جایگزینی دیتابیس، از وضعیت فعلی نسخه اضطراری تهیه می‌شود.
        string emergencyBackup = CreateBackupFile(backupFolder);

        string databasePath = AppDbContext.DatabasePath;
        string databaseFolder = Path.GetDirectoryName(databasePath)
            ?? throw new InvalidOperationException("مسیر دیتابیس معتبر نیست.");

        string temporaryPath = Path.Combine(databaseFolder, $"Restore_{Guid.NewGuid():N}.db");

        try
        {
            CopyDatabase(selectedBackupPath, temporaryPath);
            ValidateBackup(temporaryPath);

            // تمام Contextها باید پیش از این مرحله بسته شده باشند.
            SqliteConnection.ClearAllPools();

            using var source = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = temporaryPath,
                Mode = SqliteOpenMode.ReadOnly
            }.ToString());
            using var destination = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadWrite
            }.ToString());

            source.Open();
            destination.Open();
            source.BackupDatabase(destination);
            return emergencyBackup;
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
            if (File.Exists(temporaryPath + "-wal"))
                File.Delete(temporaryPath + "-wal");
            if (File.Exists(temporaryPath + "-shm"))
                File.Delete(temporaryPath + "-shm");
        }
    }

    private static string CreateBackupFile(string backupFolder)
    {
        if (!File.Exists(AppDbContext.DatabasePath))
            throw new FileNotFoundException("فایل دیتابیس برنامه پیدا نشد.", AppDbContext.DatabasePath);

        Directory.CreateDirectory(backupFolder);
        string backupPath = Path.Combine(
            backupFolder, $"ChanelReports_{DateTime.Now:yyyyMMdd_HHmmss_fff}.db");

        using var source = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = AppDbContext.DatabasePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString());
        using var destination = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = backupPath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString());

        source.Open();
        destination.Open();
        source.BackupDatabase(destination);
        return backupPath;
    }

    private static void CopyDatabase(string sourcePath, string destinationPath)
    {
        using var source = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = sourcePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString());
        using var destination = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = destinationPath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString());

        source.Open();
        destination.Open();
        source.BackupDatabase(destination);
    }

    private static void ValidateBackup(string path)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString());

        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";
        string? result = command.ExecuteScalar()?.ToString();

        if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("فایل انتخاب‌شده یک نسخه پشتیبان سالم SQLite نیست.");
    }
}