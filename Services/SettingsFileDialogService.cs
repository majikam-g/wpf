using Microsoft.Win32;
using System.IO;

namespace ChanelManagement.Services;

/// <summary>
/// نمایش پنجره‌های انتخاب پوشه و فایل در WPF
/// </summary>
public sealed class SettingsFileDialogService
{
    public string? SelectFolder(string title, string? initialPath = null)
    {
        var dialog = new OpenFolderDialog
        {
            Title = title,
            Multiselect = false
        };

        if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(initialPath))
            dialog.FolderName = initialPath;

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public string? SelectLegacyDatabaseFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "انتخاب دیتابیس پشتیبان نرم‌افزار قبلی",
            Filter = "SQLite Database (*.db)|*.db|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SelectBackupFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "انتخاب فایل پشتیبان",
            Filter = "SQLite Backup (*.db)|*.db",
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}