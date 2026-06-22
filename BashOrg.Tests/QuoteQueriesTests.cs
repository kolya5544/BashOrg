using BashOrg.Web.Models;
using BashOrg.Web.Services;

namespace BashOrg.Tests;

public sealed class QuoteQueriesTests
{
    [Fact]
    public void Latest_Returns_Approved_By_Approval_Date()
    {
        var quotes = Seed().AsQueryable().Latest().ToList();

        Assert.Equal([4, 2, 1], quotes.Select(quote => quote.Number));
    }

    [Fact]
    public void BrowsePage_Returns_Approved_By_Number()
    {
        var quotes = Seed().AsQueryable().BrowsePage(1).ToList();

        Assert.Equal([1, 2, 4], quotes.Select(quote => quote.Number));
    }

    [Fact]
    public void TopRange_Returns_Approved_By_Score()
    {
        var quotes = Seed().AsQueryable().TopRange(0).ToList();

        Assert.Equal([4, 1, 2], quotes.Select(quote => quote.Number));
    }

    [Fact]
    public void PositiveRandomCandidates_Returns_Only_Approved_Positive_Score_Quotes()
    {
        var quotes = Seed().AsQueryable().PositiveRandomCandidates().ToList();

        Assert.Equal([1, 4], quotes.Select(quote => quote.Number));
    }

    [Fact]
    public void RandomCandidates_Returns_All_Approved_Quotes()
    {
        var quotes = Seed().AsQueryable().RandomCandidates().ToList();

        Assert.Equal([1, 2, 4], quotes.Select(quote => quote.Number));
    }

    [Fact]
    public void Search_Filters_Approved_Quotes_And_Sorts_By_Number()
    {
        var quotes = Seed().AsQueryable().Search("linux", sort: 1, show: 25).ToList();

        Assert.Equal([1, 4], quotes.Select(quote => quote.Number));
    }

    [Fact]
    public void Search_Filters_Approved_Quotes_And_Sorts_By_Score()
    {
        var quotes = Seed().AsQueryable().Search("linux", sort: 0, show: 25).ToList();

        Assert.Equal([4, 1], quotes.Select(quote => quote.Number));
    }

    private static IReadOnlyList<Quote> Seed()
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        return
        [
            new Quote { Number = 1, Body = "linux support", Score = 10, Status = QuoteStatus.Approved, ApprovedAtUtc = start.AddDays(1) },
            new Quote { Number = 2, Body = "irc quote", Score = -1, Status = QuoteStatus.Approved, ApprovedAtUtc = start.AddDays(2) },
            new Quote { Number = 3, Body = "linux pending", Score = 99, Status = QuoteStatus.Pending, ApprovedAtUtc = start.AddDays(3) },
            new Quote { Number = 4, Body = "linux top", Score = 20, Status = QuoteStatus.Approved, ApprovedAtUtc = start.AddDays(4) }
        ];
    }
}
