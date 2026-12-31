using ChanelManagement.Class;

namespace ChanelManagement.Models;

/// <summary>
/// اطلاعات انتشار و مشخصات تولید مرتبط برای بارگذاری فرم ویرایش
/// </summary>
public sealed class PublicationEditData
{
    public Publication Publication { get; set; } = null!;
    public string ProductionTitle { get; set; } = string.Empty;
    public string ProductionPrimaryTopicTitle { get; set; } = string.Empty;
    public string ProductionSecondaryTopicTitle { get; set; } = string.Empty;
    public string ProductionFormatTitle { get; set; } = string.Empty;
    public string ProductionQuantityText { get; set; } = string.Empty;
}