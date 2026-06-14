namespace BashOrg.Web.Models;

public sealed class Quote
{
    public int Id { get; set; }
    public int Number { get; set; }
    public string Body { get; set; } = "";
    public int Score { get; set; }
    public QuoteStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public int FlagCount { get; set; }
    public DateTime? RemovedAtUtc { get; set; }
}
