using BashOrg.Web.Models;

namespace BashOrg.Web.Services;

public sealed record QuoteListing(
    string Title,
    IReadOnlyList<Quote> Quotes,
    int ApprovedCount,
    int PendingCount,
    int Page = 1,
    int TotalPages = 1,
    string? SearchTerm = null,
    int SearchSort = 0,
    int SearchShow = 25);
