# ChanelManagement

بازنویسی رابط کاربری سامانه مدیریت کانال از Windows Forms به WPF.

## فناوری‌ها
- C# و .NET 9
- WPF
- Entity Framework Core 9
- SQLite

## ساختار پروژه
- `Class`: موجودیت‌های دامنه
- `Data`: پیکربندی دیتابیس و Entity Framework Core
- `Models`: مدل‌های نمایشی
- `Services`: سرویس‌های برنامه
- `ViewModels`: منطق صفحات و اتصال به رابط کاربری
- `Views`: صفحات WPF

## دیتابیس
فایل SQLite در مسیر زیر کنار فایل اجرایی برنامه قرار می‌گیرد:

`ChanelReports/ChanelReports.db`

برنامه دیتابیس را به‌صورت خودکار ایجاد یا مهاجرت نمی‌دهد؛ فایل دیتابیس معتبر باید از قبل در این مسیر قرار داشته باشد.

## اجرا
فایل `ChanelManagement.sln` را با Visual Studio باز کرده و پروژه را اجرا کنید.
