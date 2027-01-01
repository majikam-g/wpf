using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace ChanelManagement.Services;

/// <summary>
/// ذخیره تنظیمات ظاهری کاربر خارج از دیتابیس برنامه
/// </summary>
public sealed class UserPreferencesService
{
    public const string DefaultFontName = "Shabnam Light FD";

    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ChanelManagement",
        "user-preferences.json");

    public string FontName { get; set; } = DefaultFontName;
    public bool IsDarkTheme { get; set; }

    public void Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return;

            var preferences = JsonSerializer.Deserialize<UserPreferencesData>(File.ReadAllText(_filePath));
            if (preferences is null)
                return;

            FontName = NormalizeFontName(preferences.FontName);
            IsDarkTheme = preferences.IsDarkTheme;
        }
        catch
        {
            // در صورت خرابی فایل تنظیمات، مقادیر پیش‌فرض استفاده می‌شوند.
            FontName = DefaultFontName;
            IsDarkTheme = false;
        }
    }

    public void Save()
    {
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(_filePath, JsonSerializer.Serialize(new UserPreferencesData
        {
            FontName = FontName,
            IsDarkTheme = IsDarkTheme
        }));
    }

    public void ApplyAppearance()
    {
        ApplyFont();
        ApplyTheme();
    }

    public void ApplyFont()
    {
        // نام خانواده‌ها دقیقاً مطابق FontManager نسخه WinForms انتخاب شده‌اند.
        string familyName = NormalizeFontName(FontName);
        Application.Current.Resources["AppFontFamily"] =
            new FontFamily($"pack://application:,,,/Fonts/#{familyName}");
    }

    private static string NormalizeFontName(string? fontName)
    {
        // سازگاری با نام‌هایی که در نسخه‌های قبلی تنظیمات ذخیره شده‌اند.
        return fontName switch
        {
            "BYekan" or "B Yekan" => "B Yekan",
            "Shabnam-FD" or "Shabnam FD" => "Shabnam FD",
            "Shabnam-Medium-FD" or "Shabnam Medium FD" => "Shabnam Medium FD",
            "Shabnam-Thin-FD" or "Shabnam Thin FD" => "Shabnam Thin FD",
            "Shabnam-Light-FD" or "Shabnam Light FD" => "Shabnam Light FD",
            _ => DefaultFontName
        };
    }

    public void ApplyTheme()
    {
        var resources = Application.Current.Resources;
        SetBrush(resources, "SidebarBackground", IsDarkTheme ? "#111827" : "#1C2A3E");
        SetBrush(resources, "PrimaryColor", IsDarkTheme ? "#6EA8FE" : "#3478D4");
        SetBrush(resources, "PageBackground", IsDarkTheme ? "#171E2B" : "#F4F6FA");
        SetBrush(resources, "SurfaceBackground", IsDarkTheme ? "#202938" : "#FFFFFF");
        SetBrush(resources, "HeaderBackground", IsDarkTheme ? "#202938" : "#FFFFFF");
        SetBrush(resources, "HeaderBorder", IsDarkTheme ? "#344155" : "#E8ECF2");
        SetBrush(resources, "TextPrimary", IsDarkTheme ? "#F1F5F9" : "#253247");
        SetBrush(resources, "TextSecondary", IsDarkTheme ? "#AAB6C8" : "#8491A5");
    }

    private static void SetBrush(ResourceDictionary resources, string key, string color)
    {
        resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }

    private sealed class UserPreferencesData
    {
        public string FontName { get; set; } = DefaultFontName;
        public bool IsDarkTheme { get; set; }
    }
}
