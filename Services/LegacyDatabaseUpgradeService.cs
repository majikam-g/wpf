using ChanelManagement.Class;
using ChanelManagement.Data;
using Microsoft.Data.Sqlite;
using System.Data;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ChanelManagement.Services;

/// <summary>
/// تبدیل دیتابیس WinForms به ساختار یکپارچه WPF، بدون اجرای Migrationهای EF.
/// </summary>
public sealed class LegacyDatabaseUpgradeService
{
    public Task<string> UpgradeAsync(
        string legacyDatabasePath,
        string emergencyBackupFolder,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(
            () => UpgradeCore(legacyDatabasePath, emergencyBackupFolder, cancellationToken),
            cancellationToken);
    }

    private string UpgradeCore(
        string legacyDatabasePath,
        string emergencyBackupFolder,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(legacyDatabasePath))
            throw new FileNotFoundException("فایل دیتابیس نسخه قدیمی پیدا نشد.", legacyDatabasePath);

        string databasePath = AppDbContext.DatabasePath;
        bool currentDatabaseExists = File.Exists(databasePath);

        if (currentDatabaseExists && string.IsNullOrWhiteSpace(emergencyBackupFolder))
            emergencyBackupFolder = Path.GetDirectoryName(legacyDatabasePath) ?? AppDbContext.DatabaseFolder;

        if (!string.IsNullOrWhiteSpace(emergencyBackupFolder))
            Directory.CreateDirectory(emergencyBackupFolder);
        string databaseFolder = AppDbContext.DatabaseFolder;
        Directory.CreateDirectory(databaseFolder);

        string stagedPath = Path.Combine(databaseFolder, $"Upgrade_{Guid.NewGuid():N}.db");
        string? emergencyPath = null;
        string? rollbackPath = null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            // فایل ورودی فقط خوانده می‌شود و هیچ تغییری روی آن انجام نمی‌گیرد.
            CopySqliteDatabase(legacyDatabasePath, stagedPath);
            ValidateLegacySource(stagedPath);
            ConvertLegacySchema(stagedPath);
            ValidateConvertedDatabase(stagedPath);

            cancellationToken.ThrowIfCancellationRequested();

            SqliteConnection.ClearAllPools();

            if (File.Exists(databasePath))
            {
                ValidateReplaceableCurrentDatabase(databasePath);

                CheckpointDatabase(databasePath);
                emergencyPath = Path.Combine(
                    emergencyBackupFolder,
                    $"BeforeLegacyImport_{DateTime.Now:yyyyMMdd_HHmmss_fff}.db");

                CopySqliteDatabase(databasePath, emergencyPath);

                rollbackPath = databasePath + $".rollback_{Guid.NewGuid():N}";
                try
                {
                    MoveIfExists(databasePath + "-wal", rollbackPath + "-wal");
                    MoveIfExists(databasePath + "-shm", rollbackPath + "-shm");
                    File.Move(databasePath, rollbackPath);
                }
                catch
                {
                    MoveIfExists(rollbackPath + "-wal", databasePath + "-wal");
                    MoveIfExists(rollbackPath + "-shm", databasePath + "-shm");
                    throw;
                }
            }

            try
            {
                File.Move(stagedPath, databasePath);
                SqliteConnection.ClearAllPools();
            }
            catch
            {
                DeleteIfExists(databasePath);
                DeleteIfExists(databasePath + "-wal");
                DeleteIfExists(databasePath + "-shm");

                if (rollbackPath is not null && File.Exists(rollbackPath))
                {
                    File.Move(rollbackPath, databasePath);
                    MoveIfExists(rollbackPath + "-wal", databasePath + "-wal");
                    MoveIfExists(rollbackPath + "-shm", databasePath + "-shm");
                }

                throw;
            }

            // حذف فایل بازگشت فقط پس از جایگزینی موفق انجام می‌شود.
            if (rollbackPath is not null)
            {
                try
                {
                    DeleteIfExists(rollbackPath);
                    DeleteIfExists(rollbackPath + "-wal");
                    DeleteIfExists(rollbackPath + "-shm");
                }
                catch
                {
                    // نسخه اضطراری جداگانه موجود است؛ فایل rollback در صورت قفل بودن باقی می‌ماند.
                }
            }

            return emergencyPath ?? string.Empty;
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            DeleteIfExists(stagedPath);
            DeleteIfExists(stagedPath + "-wal");
            DeleteIfExists(stagedPath + "-shm");
        }
    }



    private static void ValidateLegacySource(string path)
    {
        using var connection = OpenReadOnly(path);

        using var integrity = connection.CreateCommand();
        integrity.CommandText = "PRAGMA integrity_check;";
        if (!string.Equals(integrity.ExecuteScalar()?.ToString(), "ok", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("فایل دیتابیس قدیمی از نظر ساختار SQLite سالم نیست.");

        using var foreignKeys = connection.CreateCommand();
        foreignKeys.CommandText = "PRAGMA foreign_key_check;";
        using var reader = foreignKeys.ExecuteReader();
        if (reader.Read())
            throw new InvalidOperationException(
                $"دیتابیس قدیمی دارای ارتباط نامعتبر در جدول {reader.GetString(0)} است.");
    }

    private static void CheckpointDatabase(string path)
    {
        using var connection = OpenReadWrite(path);
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
        command.ExecuteNonQuery();
    }

    public static bool IsLegacyDatabase(string path)
    {
        if (!File.Exists(path))
            return false;

        try
        {
            using var connection = OpenReadOnly(path);
            return TableExists(connection, "MainTopics")
                && TableExists(connection, "SubTopics")
                && !TableExists(connection, "Topics");
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// مشخص می‌کند برنامه باید در حالت راه‌اندازی اولیه و انتقال دیتابیس اجرا شود یا خیر.
    /// </summary>
    public static bool RequiresInitialSetup(string path)
    {
        if (!File.Exists(path) || IsLegacyDatabase(path))
            return true;

        try
        {
            using var connection = OpenReadOnly(path);
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT COUNT(*)
                FROM sqlite_master
                WHERE type = 'table'
                  AND name NOT LIKE 'sqlite_%';
                """;

            return Convert.ToInt64(command.ExecuteScalar()) == 0;
        }
        catch
        {
            // در صورت ناشناخته بودن ساختار، برنامه باید وارد مسیر راه‌اندازی اولیه شود.
            return true;
        }
    }

    private static void ValidateReplaceableCurrentDatabase(string path)
    {
        using var connection = OpenReadOnly(path);
        if (TableExists(connection, "Topics"))
            throw new InvalidOperationException(
                "دیتابیس فعلی قبلاً به ساختار جدید تبدیل شده است؛ برای جلوگیری از حذف اطلاعات جدید، انتقال اولیه مجاز نیست.");

        bool hasLegacyTables = TableExists(connection, "MainTopics")
            && TableExists(connection, "SubTopics");

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*) FROM sqlite_master
            WHERE type='table'
              AND name NOT LIKE 'sqlite_%'
              AND name NOT IN ('MainTopics','SubTopics');
            """;
        long otherTables = Convert.ToInt64(command.ExecuteScalar());

        if (!hasLegacyTables && otherTables > 0)
            throw new InvalidOperationException(
                "ساختار دیتابیس فعلی نه خالی است و نه نسخه قدیمی شناخته‌شده؛ جایگزینی برای جلوگیری از حذف اطلاعات متوقف شد.");
    }

    private static void MoveIfExists(string source, string destination)
    {
        if (File.Exists(source))
            File.Move(source, destination);
    }

    private static void ConvertLegacySchema(string path)
    {
        using var connection = OpenReadWrite(path);
        Execute(connection, "PRAGMA foreign_keys = OFF;");

        using var transaction = connection.BeginTransaction();

        try
        {
            EnsureLegacySchema(connection, transaction);
            var topicMap = BuildTopicMap(connection, transaction);

            foreach (string table in new[] { "Productions", "Contents", "Publications" })
                RebuildTopicTable(connection, transaction, table, topicMap);

            Execute(connection, "DROP TABLE \"SubTopics\";", transaction);
            Execute(connection, "DROP TABLE \"MainTopics\";", transaction);
            Execute(connection, "DROP TABLE \"_LegacyTopicMap\";", transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        Execute(connection, "PRAGMA foreign_keys = ON;");
    }

    private static void EnsureLegacySchema(SqliteConnection connection, SqliteTransaction transaction)
    {
        foreach (string table in new[] { "MainTopics", "SubTopics", "Productions", "Contents", "Publications" })
        {
            if (!TableExists(connection, table, transaction))
                throw new InvalidOperationException($"ساختار دیتابیس قدیمی معتبر نیست؛ جدول {table} وجود ندارد.");
        }

        RequireColumns(connection, transaction, "MainTopics", "Id", "Title", "IsActive");
        RequireColumns(connection, transaction, "SubTopics", "Id", "Title", "IsActive", "MainTopicId");
        RequireColumns(connection, transaction, "Productions", "Id", "MainTopicId", "SubTopicId");
        RequireColumns(connection, transaction, "Contents", "Id", "MainTopicId", "SubTopicId");
        RequireColumns(connection, transaction, "Publications", "Id", "MainTopicId", "SubTopicId");

        // امضای جداول نسخه پشتیبانی‌شده؛ در صورت تفاوت نسخه، انتقال حدسی انجام نمی‌شود.
        RequireColumns(connection, transaction, "Contents",
            "Code", "ContentDate", "ContentProducerId", "Title", "StoragePath", "Description");
        RequireColumns(connection, transaction, "Productions",
            "Code", "ContentId", "Title", "Description", "ProducerId", "DeliveryDate",
            "ProductionDate", "ProductionFormatId", "Quantity", "StoragePath", "Notes",
            "BranchId", "HasLogoFile", "HasNoLogoFile", "ProductionCollectionId");
        RequireColumns(connection, transaction, "Publications",
            "Code", "PublicationDate", "Link", "Title", "Description", "ProductionId",
            "ProductionFormatId", "Quantity");
        RequireColumns(connection, transaction, "ContentProducers", "Id", "FullName", "IsActive", "FolderPath");
        RequireColumns(connection, transaction, "Producers", "Id", "FullName", "IsActive", "FolderPath");
        RequireColumns(connection, transaction, "ProductionFormats", "Id", "Title", "QuantityUnit", "IsActive");
        RequireColumns(connection, transaction, "Branches", "Id", "Title", "IsActive");
        RequireColumns(connection, transaction, "AppSettings", "Id", "ProductionRootPath", "ContentRootPath",
            "NextProductionNumber", "NextContentNumber", "NextPublicationNumber", "BackupFolderPath");
        RequireColumns(connection, transaction, "ActivityLogs", "Id", "EntityType", "EntityId",
            "ActionType", "Description", "ActivityDate");
        RequireColumns(connection, transaction, "FolderTransfers", "Id", "ProductionId", "DestinationProducerId",
            "SourcePath", "DestinationPath", "TempPath", "Status", "StartedAt", "UpdatedAt", "LastError");
        RequireColumns(connection, transaction, "ContentFolderTransfers", "Id", "ContentId",
            "DestinationContentProducerId", "SourcePath", "DestinationPath", "TempPath",
            "Status", "StartedAt", "UpdatedAt", "LastError");
        RequireColumns(connection, transaction, "ProductionCollections", "Id", "Title");

        if (TableExists(connection, "Topics", transaction))
            throw new InvalidOperationException("فایل انتخاب‌شده از قبل دارای جدول Topics است و دیتابیس نسخه قدیمی محسوب نمی‌شود.");

        // این جدول‌ها نباید خارج از سه جدول مورد انتظار به ساختار موضوعات قدیمی وابسته باشند.
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT m.name
            FROM sqlite_master m
            WHERE m.type = 'table'
              AND m.name NOT IN ('MainTopics','SubTopics','Productions','Contents','Publications','sqlite_sequence')
            """;

        using var reader = command.ExecuteReader();
        var tables = new List<string>();
        while (reader.Read())
            tables.Add(reader.GetString(0));
        reader.Close();

        foreach (string table in tables)
        {
            using var fkCommand = connection.CreateCommand();
            fkCommand.Transaction = transaction;
            fkCommand.CommandText = $"PRAGMA foreign_key_list({Quote(table)});";
            using var fkReader = fkCommand.ExecuteReader();
            while (fkReader.Read())
            {
                string target = fkReader.GetString(2);
                if (target is "MainTopics" or "SubTopics")
                    throw new InvalidOperationException(
                        $"جدول {table} نیز به موضوعات قدیمی وابسته است. انتقال خودکار برای این ساختار متوقف شد.");
            }
        }
    }

    private static Dictionary<(string Source, int OldId), int> BuildTopicMap(
        SqliteConnection connection, SqliteTransaction transaction)
    {
        var sourceTopics = new List<(string Source, int Id, string Title, bool IsActive)>();
        sourceTopics.AddRange(ReadTopics(connection, transaction, "MainTopics"));
        sourceTopics.AddRange(ReadTopics(connection, transaction, "SubTopics"));

        if (sourceTopics.Any(x => string.IsNullOrWhiteSpace(x.Title)))
            throw new InvalidOperationException("در فهرست موضوعات قدیمی عنوان خالی وجود دارد؛ ابتدا دیتابیس مبدأ را اصلاح کنید.");

        var grouped = sourceTopics.GroupBy(x => TopicService.NormalizeTitle(x.Title))
            .OrderBy(x => x.Min(y => y.Source == "MainTopics" ? 0 : 1))
            .ThenBy(x => x.Min(y => y.Id))
            .ToList();

        Execute(connection, """
            CREATE TABLE "Topics" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "Title" TEXT NOT NULL,
                "IsActive" INTEGER NOT NULL DEFAULT 1
            );
            CREATE TABLE "_LegacyTopicMap" (
                "SourceTable" TEXT NOT NULL,
                "OldId" INTEGER NOT NULL,
                "NewId" INTEGER NOT NULL,
                PRIMARY KEY ("SourceTable", "OldId")
            );
            """, transaction);
        Execute(connection, "CREATE UNIQUE INDEX \"IX_Topics_Title\" ON \"Topics\" (\"Title\");", transaction);

        var result = new Dictionary<(string Source, int OldId), int>();
        int newId = 0;

        foreach (var group in grouped)
        {
            newId++;
            // عنوان اولین مورد حفظ می‌شود؛ فعال بودن در صورت فعال بودن حداقل یکی از موارد فعال خواهد بود.
            var first = group.First();
            bool isActive = group.Any(x => x.IsActive);

            using (var insertTopic = connection.CreateCommand())
            {
                insertTopic.Transaction = transaction;
                insertTopic.CommandText = """
                    INSERT INTO "Topics" ("Id", "Title", "IsActive")
                    VALUES ($id, $title, $active);
                    """;
                insertTopic.Parameters.AddWithValue("$id", newId);
                insertTopic.Parameters.AddWithValue("$title", first.Title.Trim());
                insertTopic.Parameters.AddWithValue("$active", isActive ? 1 : 0);
                insertTopic.ExecuteNonQuery();
            }

            foreach (var item in group)
            {
                result[(item.Source, item.Id)] = newId;
                using var map = connection.CreateCommand();
                map.Transaction = transaction;
                map.CommandText = """
                    INSERT INTO "_LegacyTopicMap" ("SourceTable", "OldId", "NewId")
                    VALUES ($source, $oldId, $newId);
                    """;
                map.Parameters.AddWithValue("$source", item.Source);
                map.Parameters.AddWithValue("$oldId", item.Id);
                map.Parameters.AddWithValue("$newId", newId);
                map.ExecuteNonQuery();
            }
        }

        return result;
    }

    private static List<(string Source, int Id, string Title, bool IsActive)> ReadTopics(
        SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        var result = new List<(string, int, string, bool)>();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT \"Id\", \"Title\", \"IsActive\" FROM {Quote(table)} ORDER BY \"Id\";";
        using var reader = command.ExecuteReader();

        while (reader.Read())
            result.Add((table, reader.GetInt32(0), reader.GetString(1), reader.GetInt64(2) != 0));

        return result;
    }

    private static void RebuildTopicTable(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string table,
        Dictionary<(string Source, int OldId), int> topicMap)
    {
        long originalRowCount = GetRowCount(connection, transaction, table);
        long? originalSequence = GetSequence(connection, transaction, table);
        var columns = ReadColumns(connection, transaction, table);
        var foreignKeys = ReadForeignKeys(connection, transaction, table);
        var schemaObjects = ReadSchemaObjects(connection, transaction, table);

        var oldMain = columns.FirstOrDefault(x => x.Name.Equals("MainTopicId", StringComparison.OrdinalIgnoreCase));
        var oldSub = columns.FirstOrDefault(x => x.Name.Equals("SubTopicId", StringComparison.OrdinalIgnoreCase));
        if (oldMain is null || oldSub is null)
            throw new InvalidOperationException($"ستون‌های موضوعی جدول {table} کامل نیستند.");

        // اعتبارسنجی شناسه‌های قدیمی در C# انجام می‌شود تا به نحو زیرپرس‌وجوی SQLite وابسته نباشد.
        using (var check = connection.CreateCommand())
        {
            check.Transaction = transaction;
            check.CommandText = "SELECT " + Quote("MainTopicId") + ", " + Quote("SubTopicId") +
                                " FROM " + Quote(table) + ";";

            using var reader = check.ExecuteReader();
            while (reader.Read())
            {
                int? mainTopicId = reader.IsDBNull(0) ? null : reader.GetInt32(0);
                int? subTopicId = reader.IsDBNull(1) ? null : reader.GetInt32(1);

                if (mainTopicId.HasValue &&
                    !topicMap.ContainsKey(("MainTopics", mainTopicId.Value)))
                {
                    throw new InvalidOperationException(
                        $"در جدول {table} شناسه موضوع اصلی {mainTopicId.Value} معتبر نیست.");
                }

                if (subTopicId.HasValue &&
                    !topicMap.ContainsKey(("SubTopics", subTopicId.Value)))
                {
                    throw new InvalidOperationException(
                        $"در جدول {table} شناسه موضوع فرعی {subTopicId.Value} معتبر نیست.");
                }
            }
        }

        string temporaryTable = $"_New_{table}";
        Execute(connection, $"DROP TABLE IF EXISTS {Quote(temporaryTable)};", transaction);

        var retainedColumns = columns
            .Where(x => x.Name != "MainTopicId" && x.Name != "SubTopicId")
            .ToList();

        var definitions = retainedColumns.Select(x => BuildColumnDefinition(x, columns.Count(c => c.PrimaryKeyOrder > 0) == 1
            && x.PrimaryKeyOrder > 0
            && x.Type.Equals("INTEGER", StringComparison.OrdinalIgnoreCase)
            && ReadCreateSql(connection, transaction, table).Contains("AUTOINCREMENT", StringComparison.OrdinalIgnoreCase)));

        var tableConstraints = new List<string>();
        var compositeKeys = retainedColumns.Where(x => x.PrimaryKeyOrder > 0).OrderBy(x => x.PrimaryKeyOrder).ToList();
        if (compositeKeys.Count > 1)
            tableConstraints.Add($"PRIMARY KEY ({string.Join(", ", compositeKeys.Select(x => Quote(x.Name)))})");

        foreach (var fkGroup in foreignKeys.GroupBy(x => x.Id))
        {
            var fkRows = fkGroup.OrderBy(x => x.Sequence).ToList();
            if (fkRows.Any(x => x.Table is "MainTopics" or "SubTopics"))
                continue;

            string from = string.Join(", ", fkRows.Select(x => Quote(x.From)));
            string to = string.Join(", ", fkRows.Select(x => Quote(x.To)));
            var first = fkRows[0];
            tableConstraints.Add(
                $"FOREIGN KEY ({from}) REFERENCES {Quote(first.Table)} ({to}) ON UPDATE {first.OnUpdate} ON DELETE {first.OnDelete}");
        }

        tableConstraints.Add($"FOREIGN KEY ({Quote("PrimaryTopicId")}) REFERENCES {Quote("Topics")} ({Quote("Id")}) ON DELETE RESTRICT");
        tableConstraints.Add($"FOREIGN KEY ({Quote("SecondaryTopicId")}) REFERENCES {Quote("Topics")} ({Quote("Id")}) ON DELETE RESTRICT");

        bool primaryRequired = table == "Contents" && oldMain.NotNull;
        definitions = definitions.Append(
            $"{Quote("PrimaryTopicId")} INTEGER {(primaryRequired ? "NOT NULL" : "NULL")}");
        definitions = definitions.Append($"{Quote("SecondaryTopicId")} INTEGER NULL");

        string createSql = $"CREATE TABLE {Quote(temporaryTable)} ({string.Join(", ", definitions.Concat(tableConstraints))});";
        Execute(connection, createSql, transaction);

        var targetNames = retainedColumns.Select(x => Quote(x.Name))
            .Concat(new[] { Quote("PrimaryTopicId"), Quote("SecondaryTopicId") });
        var sourceNames = retainedColumns.Select(x => $"r.{Quote(x.Name)}")
            .Concat(new[]
            {
                "(SELECT m.\"NewId\" FROM \"_LegacyTopicMap\" m WHERE m.\"SourceTable\"='MainTopics' AND m.\"OldId\"=r.\"MainTopicId\")",
                "CASE WHEN (SELECT m.\"NewId\" FROM \"_LegacyTopicMap\" m WHERE m.\"SourceTable\"='MainTopics' AND m.\"OldId\"=r.\"MainTopicId\") = (SELECT m.\"NewId\" FROM \"_LegacyTopicMap\" m WHERE m.\"SourceTable\"='SubTopics' AND m.\"OldId\"=r.\"SubTopicId\") THEN NULL ELSE (SELECT m.\"NewId\" FROM \"_LegacyTopicMap\" m WHERE m.\"SourceTable\"='SubTopics' AND m.\"OldId\"=r.\"SubTopicId\") END"
            });

        Execute(connection, $"""
            INSERT INTO {Quote(temporaryTable)} ({string.Join(", ", targetNames)})
            SELECT {string.Join(", ", sourceNames)}
            FROM {Quote(table)} r;
            """, transaction);

        long convertedRowCount = GetRowCount(connection, transaction, temporaryTable);
        if (convertedRowCount != originalRowCount)
            throw new InvalidOperationException(
                $"تعداد رکوردهای جدول {table} پس از تبدیل تغییر کرده است. انتقال متوقف شد.");

        using (var duplicateTopicCheck = connection.CreateCommand())
        {
            duplicateTopicCheck.Transaction = transaction;
            duplicateTopicCheck.CommandText = $"""
                SELECT COUNT(*) FROM {Quote(temporaryTable)}
                WHERE "SecondaryTopicId" IS NOT NULL
                  AND "SecondaryTopicId" = "PrimaryTopicId";
                """;
            if (Convert.ToInt64(duplicateTopicCheck.ExecuteScalar()) > 0)
                throw new InvalidOperationException(
                    $"در جدول {table} موضوع اول و دوم یکسان شده‌اند؛ انتقال متوقف شد.");
        }

        Execute(connection, $"DROP TABLE {Quote(table)};", transaction);
        Execute(connection, $"ALTER TABLE {Quote(temporaryTable)} RENAME TO {Quote(table)};", transaction);
        if (originalSequence.HasValue)
            PreserveSequence(connection, transaction, table, originalSequence.Value);

        foreach (string sql in schemaObjects)
        {
            string updated = sql;
            updated = Regex.Replace(updated, @"\bMainTopicId\b", "PrimaryTopicId");
            updated = Regex.Replace(updated, @"\bSubTopicId\b", "SecondaryTopicId");
            Execute(connection, updated, transaction);
        }
    }



    private static long? GetSequence(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        if (!TableExists(connection, "sqlite_sequence", transaction))
            return null;

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT seq FROM sqlite_sequence WHERE name=$name;";
        command.Parameters.AddWithValue("$name", table);
        object? value = command.ExecuteScalar();
        return value is null || value is DBNull ? null : Convert.ToInt64(value);
    }

    private static void PreserveSequence(
        SqliteConnection connection, SqliteTransaction transaction, string table, long oldSequence)
    {
        using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = """
            UPDATE sqlite_sequence
            SET seq = CASE WHEN seq < $sequence THEN $sequence ELSE seq END
            WHERE name=$name;
            """;
        update.Parameters.AddWithValue("$sequence", oldSequence);
        update.Parameters.AddWithValue("$name", table);
        if (update.ExecuteNonQuery() == 0)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO sqlite_sequence(name, seq) VALUES($name, $sequence);";
            insert.Parameters.AddWithValue("$name", table);
            insert.Parameters.AddWithValue("$sequence", oldSequence);
            insert.ExecuteNonQuery();
        }
    }

    private static long GetRowCount(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT COUNT(*) FROM {Quote(table)};";
        return Convert.ToInt64(command.ExecuteScalar());
    }

    private static string BuildColumnDefinition(ColumnInfo column, bool autoIncrement)
    {
        var parts = new List<string> { Quote(column.Name) };
        if (!string.IsNullOrWhiteSpace(column.Type))
            parts.Add(column.Type);

        if (column.PrimaryKeyOrder == 1 && column.IsSinglePrimaryKey)
        {
            parts.Add("PRIMARY KEY");
            if (autoIncrement)
                parts.Add("AUTOINCREMENT");
        }
        else if (column.NotNull)
        {
            parts.Add("NOT NULL");
        }

        if (column.DefaultValue is not null)
            parts.Add($"DEFAULT {column.DefaultValue}");

        return string.Join(" ", parts);
    }

    private static List<ColumnInfo> ReadColumns(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        var result = new List<ColumnInfo>();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"PRAGMA table_info({Quote(table)});";
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            result.Add(new ColumnInfo
            {
                Name = reader.GetString(1),
                Type = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                NotNull = reader.GetInt64(3) != 0,
                DefaultValue = reader.IsDBNull(4) ? null : reader.GetString(4),
                PrimaryKeyOrder = reader.GetInt32(5)
            });
        }

        int keyCount = result.Count(x => x.PrimaryKeyOrder > 0);
        foreach (var column in result)
            column.IsSinglePrimaryKey = keyCount == 1;

        return result;
    }

    private static List<ForeignKeyInfo> ReadForeignKeys(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        var result = new List<ForeignKeyInfo>();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"PRAGMA foreign_key_list({Quote(table)});";
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            result.Add(new ForeignKeyInfo
            {
                Id = reader.GetInt32(0),
                Sequence = reader.GetInt32(1),
                Table = reader.GetString(2),
                From = reader.GetString(3),
                To = reader.GetString(4),
                OnUpdate = reader.GetString(5),
                OnDelete = reader.GetString(6)
            });
        }

        return result;
    }

    private static List<string> ReadSchemaObjects(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        var result = new List<string>();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT sql FROM sqlite_master
            WHERE tbl_name=$table AND type IN ('index','trigger') AND sql IS NOT NULL
            ORDER BY type, name;
            """;
        command.Parameters.AddWithValue("$table", table);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            result.Add(reader.GetString(0));
        return result;
    }

    private static string ReadCreateSql(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT sql FROM sqlite_master WHERE type='table' AND name=$name;";
        command.Parameters.AddWithValue("$name", table);
        return command.ExecuteScalar()?.ToString() ?? string.Empty;
    }

    private static void RequireColumns(SqliteConnection connection, SqliteTransaction transaction, string table, params string[] required)
    {
        var columns = ReadColumns(connection, transaction, table).Select(x => x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = required.Where(x => !columns.Contains(x)).ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException($"ساختار جدول {table} با نسخه پشتیبانی‌شده سازگار نیست. ستون‌های مفقود: {string.Join(", ", missing)}");
    }

    private static bool TableExists(SqliteConnection connection, string table, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM sqlite_master WHERE type='table' AND name=$name);";
        command.Parameters.AddWithValue("$name", table);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    private static bool HasTable(string path, string table)
    {
        if (!File.Exists(path))
            return false;
        using var connection = OpenReadOnly(path);
        return TableExists(connection, table);
    }

    private static void ValidateConvertedDatabase(string path)
    {
        using var connection = OpenReadOnly(path);
        using var integrity = connection.CreateCommand();
        integrity.CommandText = "PRAGMA integrity_check;";
        if (!string.Equals(integrity.ExecuteScalar()?.ToString(), "ok", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("بررسی سلامت دیتابیس تبدیل‌شده ناموفق بود.");

        using var fk = connection.CreateCommand();
        fk.CommandText = "PRAGMA foreign_key_check;";
        using var reader = fk.ExecuteReader();
        if (reader.Read())
            throw new InvalidOperationException($"پس از انتقال، رابطه نامعتبر در جدول {reader.GetString(0)} شناسایی شد.");

        foreach (string table in new[] { "Topics", "Productions", "Contents", "Publications" })
            if (!TableExists(connection, table))
                throw new InvalidOperationException($"جدول ضروری {table} در دیتابیس مقصد ایجاد نشده است.");

        foreach (string table in new[] { "Productions", "Contents", "Publications" })
            RequireColumns(connection, null!, table, "PrimaryTopicId", "SecondaryTopicId");
    }

    private static void CopySqliteDatabase(string sourcePath, string destinationPath)
    {
        DeleteIfExists(destinationPath);
        using var source = OpenReadOnly(sourcePath);
        using var destination = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = destinationPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString());
        source.Open();
        destination.Open();
        source.BackupDatabase(destination);
    }

    private static SqliteConnection OpenReadOnly(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            ForeignKeys = true,
            Pooling = false
        }.ToString());
        connection.Open();
        return connection;
    }

    private static SqliteConnection OpenReadWrite(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = false,
            Pooling = false
        }.ToString());
        connection.Open();
        return connection;
    }

    private static void Execute(SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException ex)
        {
            // متن دستور ناموفق برای شناسایی دقیق خطای ساختار دیتابیس در پیام خطا درج می‌شود.
            throw new InvalidOperationException(
                $"اجرای دستور SQL در تبدیل دیتابیس ناموفق بود.\n\nدستور:\n{sql}\n\nجزئیات SQLite: {ex.Message}",
                ex);
        }
    }

    private static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"") + "\"";

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }

    private sealed class ColumnInfo
    {
        public string Name { get; init; } = string.Empty;
        public string Type { get; init; } = string.Empty;
        public bool NotNull { get; init; }
        public string? DefaultValue { get; init; }
        public int PrimaryKeyOrder { get; init; }
        public bool IsSinglePrimaryKey { get; set; }
    }

    private sealed class ForeignKeyInfo
    {
        public int Id { get; init; }
        public int Sequence { get; init; }
        public string Table { get; init; } = string.Empty;
        public string From { get; init; } = string.Empty;
        public string To { get; init; } = string.Empty;
        public string OnUpdate { get; init; } = "NO ACTION";
        public string OnDelete { get; init; } = "NO ACTION";
    }
}
