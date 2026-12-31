namespace ChanelManagement.Class;

/// <summary>
/// موضوع مستقل؛ موضوع اول و دوم هر دو از همین جدول انتخاب می‌شوند.
/// </summary>
public sealed class Topic
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<Production> PrimaryProductions { get; set; } = new List<Production>();
    public ICollection<Production> SecondaryProductions { get; set; } = new List<Production>();
    public ICollection<Content> PrimaryContents { get; set; } = new List<Content>();
    public ICollection<Content> SecondaryContents { get; set; } = new List<Content>();
}
