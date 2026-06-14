namespace BashOrg.Web.Models;

public sealed class Vote
{
    public int Id { get; set; }
    public int QuoteId { get; set; }
    public Quote Quote { get; set; } = null!;
    public VoteDirection Direction { get; set; }
    public string Fingerprint { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}
