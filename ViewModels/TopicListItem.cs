namespace ChanelManagement.ViewModels;

/// <summary>
/// اطلاعات نمایشی یک موضوع در فهرست
/// </summary>
public sealed class TopicListItem
{
    public int Id { get; init; }
    public int? MainTopicId { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public string StatusText => IsActive ? "فعال" : "غیرفعال";
}
