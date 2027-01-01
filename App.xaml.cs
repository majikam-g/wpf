using ChanelManagement.Data;
using ChanelManagement.Services;
using ChanelManagement.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.IO;
using System.Windows;

namespace ChanelManagement;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            _host = Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    services.AddDbContextFactory<AppDbContext>(options =>
                    {
                        Directory.CreateDirectory(AppDbContext.DatabaseFolder);
                        options.UseSqlite(
                            $"Data Source={AppDbContext.DatabasePath};Foreign Keys=True;Pooling=False");
                    });

                    services.AddTransient<DatabaseConnectionService>();
                    services.AddTransient<DashboardService>();
                    services.AddTransient<BranchService>();
                    services.AddTransient<ContentProducerService>();
                    services.AddTransient<ContentService>();
                    services.AddTransient<ProductionService>();
                    services.AddTransient<PublicationService>();
                    services.AddTransient<ProducerService>();
                    services.AddTransient<SettingsService>();
                    services.AddSingleton<UserPreferencesService>();
                    services.AddTransient<DatabaseBackupService>();
                    services.AddTransient<LegacyDatabaseUpgradeService>();
                    services.AddTransient<TopicService>();
                    services.AddSingleton<SettingsFileDialogService>();
                    services.AddTransient<ProductionFormatService>();
                    services.AddSingleton<ReportService>();

                    services.AddSingleton<DashboardViewModel>();
                    services.AddSingleton<BranchesViewModel>();
                    services.AddSingleton<ContentProducersViewModel>();
                    services.AddSingleton<ContentsViewModel>();
                    services.AddSingleton<ProductionsViewModel>();
                    services.AddSingleton<PublicationsViewModel>();
                    services.AddSingleton<ProducersViewModel>();
                    services.AddSingleton<ProductionFormatsViewModel>();
                    services.AddSingleton<TopicsViewModel>();
                    services.AddSingleton<ReportsViewModel>();
                    services.AddSingleton<SettingsViewModel>();
                    services.AddSingleton<MainWindowViewModel>();
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            await _host.StartAsync();

            var userPreferences = _host.Services.GetRequiredService<UserPreferencesService>();
            userPreferences.Load();
            userPreferences.ApplyAppearance();

            var databaseService =
                _host.Services.GetRequiredService<DatabaseConnectionService>();

            bool databaseExists = File.Exists(AppDbContext.DatabasePath);
            if (databaseExists && !await databaseService.CanConnectAsync())
            {
                MessageBox.Show(
                    $"اتصال به دیتابیس برقرار نشد.\n\nمسیر دیتابیس:\n{AppDbContext.DatabasePath}\n\n" +
                    "وجود فایل دیتابیس و دسترسی برنامه به آن را بررسی کنید.",
                    "خطای اتصال به دیتابیس",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown();
                return;
            }

            var mainWindow = _host.Services.GetRequiredService<MainWindow>();

            // در اولین اجرا یا هنگام استفاده از دیتابیس قدیمی، ابتدا صفحه تنظیمات نمایش داده می‌شود.
            if (!databaseExists || LegacyDatabaseUpgradeService.RequiresInitialSetup(AppDbContext.DatabasePath))
            {
                var mainViewModel = _host.Services.GetRequiredService<MainWindowViewModel>();
                mainViewModel.ShowInitialSetup();
            }

            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"خطا در راه‌اندازی برنامه:\n\n{ex.Message}",
                "خطای برنامه",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown();
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}