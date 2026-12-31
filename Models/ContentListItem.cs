namespace ChanelManagement.Models;

/// <summary>
/// اطلاعات نمایشی هر ردیف فهرست محتواها
/// </summary>
public sealed class ContentListItem
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateOnly ContentDate { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ContentProducerName { get; set; } = string.Empty;
    public string PrimaryTopicTitle { get; set; } = string.Empty;
    public string SecondaryTopicTitle { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PersianDate => ContentDate.ToString("yyyy/MM/dd");
}