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
    // مدیریت چرخه عمر برنامه و سرویس‌های ثبت‌شده
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            // ساخت Host و ثبت سرویس‌های برنامه
            _host = Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    // ثبت Factory برای ساخت نمونه‌های AppDbContext
                    services.AddDbContextFactory<AppDbContext>(options =>
                    {
                        // ایجاد پوشه دیتابیس در صورت نبودن آن
                        Directory.CreateDirectory(AppDbContext.DatabaseFolder);

                        // تنظیم اتصال به دیتابیس SQLite
                        options.UseSqlite(
                            $"Data Source={AppDbContext.DatabasePath};Foreign Keys=True");
                    });

                    // ثبت سرویس بررسی اتصال دیتابیس
                    services.AddTransient<DatabaseConnectionService>();

                    // ثبت سرویس دریافت اطلاعات داشبورد
                    services.AddTransient<DashboardService>();

                    // ثبت ViewModel داشبورد
                    services.AddSingleton<DashboardViewModel>();

                    // ثبت ViewModel پنجره اصلی
                    services.AddSingleton<MainWindowViewModel>();

                    // ثبت پنجره اصلی برنامه
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            // راه‌اندازی سرویس‌های Host
            await _host.StartAsync();

            // بررسی وجود فایل دیتابیس و امکان اتصال به آن
            var databaseService =
                _host.Services.GetRequiredService<DatabaseConnectionService>();

            var isConnected = await databaseService.CanConnectAsync();

            if (!isConnected)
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

            // دریافت و نمایش پنجره اصلی از طریق DI
            var mainWindow = _host.Services.GetRequiredService<MainWindow>();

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
        // توقف و آزادسازی منابع Host هنگام خروج از برنامه
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}