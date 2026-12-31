namespace ChanelManagement.Models;

/// <summary>
/// اطلاعات خلاصه انتشار برای نمایش در فهرست
/// </summary>
public sealed class PublicationListItem
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string PublicationDate { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public string PrimaryTopicTitle { get; set; } = string.Empty;
    public string SecondaryTopicTitle { get; set; } = string.Empty;
    public string FormatTitle { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
}