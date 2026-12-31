using System.Globalization;

namespace ChanelManagement.Models;

/// <summary>
/// اطلاعات خلاصه تولید برای نمایش در فهرست
/// </summary>
public sealed class ProductionListItem
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ContentTitle { get; set; } = string.Empty;
    public string CollectionTitle { get; set; } = string.Empty;
    public string ProducerName { get; set; } = string.Empty;
    public string DeliveryDate { get; set; } = string.Empty;
    public string ProductionDate { get; set; } = string.Empty;
    public string FormatTitle { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string QuantityText { get; set; } = string.Empty;
    public string PrimaryTopicTitle { get; set; } = string.Empty;
    public string SecondaryTopicTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
}
