namespace ChanelManagement.ViewModels;

/// <summary>
/// اطلاعات نمایشی تهیه‌کننده محتوا در جدول
/// </summary>
public sealed class ContentProducerListItem
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string FolderPath { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public string StatusText => IsActive ? "فعال" : "غیرفعال";
}