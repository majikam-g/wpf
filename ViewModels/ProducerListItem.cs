namespace ChanelManagement.ViewModels;

/// <summary>
/// اطلاعات نمایشی هر تولیدکننده
/// </summary>
public sealed class ProducerListItem
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string FolderPath { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public string StatusText => IsActive ? "فعال" : "غیرفعال";
}
