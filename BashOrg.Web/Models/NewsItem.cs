namespace BashOrg.Web.Models;

public sealed class NewsItem
{
    public int Id { get; set; }
    public DateOnly PublishedOn { get; set; }
    public string Body { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
}
