namespace ChanelManagement.ViewModels;

/// <summary>
/// اطلاعات هر گزینه در منوی کناری برنامه
/// </summary>
public sealed class NavigationItem
{
    public string Title { get; }
    public string Description { get; }
    public string Symbol { get; }
    public bool IsGroupEnd { get; }

    public NavigationItem(
        string title,
        string description,
        string symbol,
        bool isGroupEnd = false)
    {
        Title = title;
        Description = description;
        Symbol = symbol;
        IsGroupEnd = isGroupEnd;
    }
}