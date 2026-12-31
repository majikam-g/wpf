namespace ChanelManagement.ViewModels;

/// <summary>
/// اطلاعات نمایشی قالب تولید
/// </summary>
public sealed class ProductionFormatListItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string QuantityUnit { get; init; } = string.Empty;
    public string QuantityUnitText => QuantityUnit == "Minute" ? "مدت‌زمان" : "تعدادی";
    public bool IsActive { get; init; }
    public string StatusText => IsActive ? "فعال" : "غیرفعال";
}