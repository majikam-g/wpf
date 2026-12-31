namespace ChanelManagement.ViewModels;

/// <summary>
/// داده‌های نمایشی هر ردیف در فهرست شعب
/// </summary>
public sealed class BranchListItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public string StatusText => IsActive ? "فعال" : "غیرفعال";
}
