using ChanelManagement.Class;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace ChanelManagement.Data;

public sealed class AppDbContext : DbContext
{
    // نام پوشه حاوی فایل دیتابیس
    private const string DatabaseFolderName = "ChanelReports";

    // مسیر کامل پوشه دیتابیس در کنار فایل اجرایی برنامه
    public static string DatabaseFolder =>
        Path.Combine(AppContext.BaseDirectory, DatabaseFolderName);

    // مسیر کامل فایل دیتابیس
    public static string DatabasePath =>
        Path.Combine(DatabaseFolder, "ChanelReports.db");

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // سازنده جایگزین برای استفاده خارج از DI
    public AppDbContext()
    {
    }

    public DbSet<Content> Contents => Set<Content>();
    public DbSet<Production> Productions => Set<Production>();
    public DbSet<Publication> Publications => Set<Publication>();
    public DbSet<ContentProducer> ContentProducers => Set<ContentProducer>();
    public DbSet<Producer> Producers => Set<Producer>();
    public DbSet<MainTopic> MainTopics => Set<MainTopic>();
    public DbSet<SubTopic> SubTopics => Set<SubTopic>();
    public DbSet<ProductionFormat> ProductionFormats => Set<ProductionFormat>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<FolderTransfer> FolderTransfers => Set<FolderTransfer>();
    public DbSet<ContentFolderTransfer> ContentFolderTransfers => Set<ContentFolderTransfer>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<ProductionCollection> ProductionCollections => Set<ProductionCollection>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            Directory.CreateDirectory(DatabaseFolder);

            optionsBuilder.UseSqlite(
                $"Data Source={DatabasePath};Foreign Keys=True");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureContents(modelBuilder);
        ConfigureProductions(modelBuilder);
        ConfigurePublications(modelBuilder);
        ConfigureContentProducers(modelBuilder);
        ConfigureProducers(modelBuilder);
        ConfigureMainTopics(modelBuilder);
        ConfigureSubTopics(modelBuilder);
        ConfigureProductionFormats(modelBuilder);
        ConfigureBranches(modelBuilder);
        ConfigureAppSettings(modelBuilder);
        ConfigureFolderTransfers(modelBuilder);
        ConfigureContentFolderTransfers(modelBuilder);
        ConfigureProductionCollections(modelBuilder);
    }

    private static void ConfigureContents(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Content>(entity =>
        {
            entity.ToTable("Contents");

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.ContentDate);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(300);

            entity.Property(x => x.ContentDate).IsRequired();
            entity.Property(x => x.StoragePath).IsRequired();

            entity.HasOne(x => x.ContentProducer)
                .WithMany(x => x.Contents)
                .HasForeignKey(x => x.ContentProducerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.MainTopic)
                .WithMany(x => x.Contents)
                .HasForeignKey(x => x.MainTopicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.SubTopic)
                .WithMany(x => x.Contents)
                .HasForeignKey(x => new { x.SubTopicId, x.MainTopicId })
                .HasPrincipalKey(x => new { x.Id, x.MainTopicId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureProductions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Production>(entity =>
        {
            entity.ToTable("Productions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Code)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(x => x.Code).IsUnique();

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(300);

            entity.Property(x => x.Description).HasMaxLength(2000);
            entity.Property(x => x.StoragePath).HasMaxLength(1000);
            entity.Property(x => x.Notes).HasMaxLength(2000);

            entity.Property(x => x.Quantity)
                .HasConversion<double>()
                .IsRequired();

            entity.Property(x => x.DeliveryDate).IsRequired();
            entity.Property(x => x.HasLogoFile).IsRequired();
            entity.Property(x => x.HasNoLogoFile).IsRequired();

            entity.HasIndex(x => x.ContentId);
            entity.HasIndex(x => x.MainTopicId);
            entity.HasIndex(x => x.SubTopicId);
            entity.HasIndex(x => x.ProducerId);

            entity.HasOne(x => x.Content)
                .WithMany(x => x.Productions)
                .HasForeignKey(x => x.ContentId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.MainTopic)
                .WithMany()
                .HasForeignKey(x => x.MainTopicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.SubTopic)
                .WithMany()
                .HasForeignKey(x => x.SubTopicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Producer)
                .WithMany(x => x.Productions)
                .HasForeignKey(x => x.ProducerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ProductionFormat)
                .WithMany(x => x.Productions)
                .HasForeignKey(x => x.ProductionFormatId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Branch)
                .WithMany(x => x.Productions)
                .HasForeignKey(x => x.BranchId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurePublications(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Publication>(entity =>
        {
            entity.ToTable("Publications");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Code)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(x => x.Code).IsUnique();

            entity.Property(x => x.Link)
                .IsRequired()
                .HasMaxLength(2000);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(300);

            entity.Property(x => x.Description).HasMaxLength(2000);
            entity.Property(x => x.PublicationDate).IsRequired();

            entity.HasIndex(x => x.PublicationDate);

            entity.HasOne(x => x.Production)
                .WithMany(x => x.Publications)
                .HasForeignKey(x => x.ProductionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.MainTopic)
                .WithMany()
                .HasForeignKey(x => x.MainTopicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.SubTopic)
                .WithMany()
                .HasForeignKey(x => x.SubTopicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ProductionFormat)
                .WithMany()
                .HasForeignKey(x => x.ProductionFormatId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureContentProducers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ContentProducer>(entity =>
        {
            entity.ToTable("ContentProducers");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.FullName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.FolderPath).IsRequired();

            entity.HasIndex(x => x.FullName);
        });
    }

    private static void ConfigureProducers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Producer>(entity =>
        {
            entity.ToTable("Producers");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.FullName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.IsActive).HasDefaultValue(true);

            entity.Property(x => x.FolderPath)
                .IsRequired()
                .HasDefaultValue("");

            entity.HasIndex(x => x.FullName);
        });
    }

    private static void ConfigureMainTopics(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MainTopic>(entity =>
        {
            entity.ToTable("MainTopics");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.IsActive).HasDefaultValue(true);

            entity.HasIndex(x => x.Title);
        });
    }

    private static void ConfigureSubTopics(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SubTopic>(entity =>
        {
            entity.ToTable("SubTopics");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.IsActive).HasDefaultValue(true);

            entity.HasAlternateKey(x => new
            {
                x.Id,
                x.MainTopicId
            });

            entity.HasOne(x => x.MainTopic)
                .WithMany(x => x.SubTopics)
                .HasForeignKey(x => x.MainTopicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.MainTopicId,
                x.Title
            });
        });
    }

    private static void ConfigureProductionFormats(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductionFormat>(entity =>
        {
            entity.ToTable("ProductionFormats");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.QuantityUnit)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("Count");

            entity.Property(x => x.IsActive).HasDefaultValue(true);

            entity.HasIndex(x => x.Title).IsUnique();
        });
    }

    private static void ConfigureBranches(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("Branches");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.IsActive).IsRequired();

            entity.HasIndex(x => x.Title).IsUnique();
        });
    }

    private static void ConfigureAppSettings(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppSetting>(entity =>
        {
            entity.ToTable("AppSettings");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ProductionRootPath).IsRequired();
            entity.Property(x => x.ContentRootPath).IsRequired();

            entity.Property(x => x.NextProductionNumber)
                .IsRequired()
                .HasDefaultValue(1000);
        });
    }

    private static void ConfigureFolderTransfers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FolderTransfer>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.SourcePath).IsRequired();
            entity.Property(x => x.DestinationPath).IsRequired();
            entity.Property(x => x.TempPath).IsRequired();
            entity.Property(x => x.Status).IsRequired();

            entity.HasOne(x => x.Production)
                .WithMany(x => x.FolderTransfers)
                .HasForeignKey(x => x.ProductionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.DestinationProducer)
                .WithMany()
                .HasForeignKey(x => x.DestinationProducerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.ProductionId);
            entity.HasIndex(x => x.Status);
        });
    }

    private static void ConfigureContentFolderTransfers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ContentFolderTransfer>(entity =>
        {
            entity.ToTable("ContentFolderTransfers");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.SourcePath).IsRequired();
            entity.Property(x => x.DestinationPath).IsRequired();
            entity.Property(x => x.TempPath).IsRequired();
            entity.Property(x => x.Status).IsRequired();

            entity.HasOne(x => x.Content)
                .WithMany()
                .HasForeignKey(x => x.ContentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.DestinationContentProducer)
                .WithMany()
                .HasForeignKey(x => x.DestinationContentProducerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.ContentId);
            entity.HasIndex(x => x.Status);
        });
    }
    private static void ConfigureProductionCollections(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductionCollection>()
            .ToTable("ProductionCollections");

        modelBuilder.Entity<Production>()
            .HasOne(x => x.ProductionCollection)
            .WithMany(x => x.Productions)
            .HasForeignKey(x => x.ProductionCollectionId)
            .OnDelete(DeleteBehavior.SetNull);
    }

}