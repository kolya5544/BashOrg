using BashOrg.Web.Data;
using BashOrg.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BashOrg.Web.Services;

public sealed class QuoteService(BashOrgDbContext db)
{
    private const int FlagRemovalThreshold = 3;

    public async Task<Quote?> GetApprovedByNumberAsync(int number)
    {
        return await db.Quotes.Approved().FirstOrDefaultAsync(quote => quote.Number == number);
    }

    public async Task<QuoteListing> BuildListingAsync(IQueryCollection query)
    {
        var approvedCount = await db.Quotes.CountAsync(quote => quote.Status == QuoteStatus.Approved);
        var pendingCount = await db.Quotes.CountAsync(quote => quote.Status == QuoteStatus.Pending);

        if (query.ContainsKey("latest"))
        {
            return new QuoteListing("Latest 50 Quotes", await db.Quotes.Latest().ToListAsync(), approvedCount, pendingCount);
        }

        if (query.ContainsKey("top2"))
        {
            return new QuoteListing("Top 100-200 Quotes", await db.Quotes.TopRange(100).ToListAsync(), approvedCount, pendingCount);
        }

        if (query.ContainsKey("top"))
        {
            return new QuoteListing("Top 100 Quotes", await db.Quotes.TopRange(0).ToListAsync(), approvedCount, pendingCount);
        }

        if (query.ContainsKey("browse"))
        {
            var page = ReadInt(query, "p", 1);
            if (page == 1 && int.TryParse(query["browse"], out var selectedPage))
            {
                page = selectedPage;
            }

            var totalPages = Math.Max(1, (int)Math.Ceiling(approvedCount / (double)QuoteQueries.PageSize));
            page = Math.Clamp(page, 1, totalPages);
            return new QuoteListing("Browse Quotes", await db.Quotes.BrowsePage(page).ToListAsync(), approvedCount, pendingCount, page, totalPages);
        }

        if (query.ContainsKey("random1"))
        {
            var quotes = await db.Quotes.PositiveRandomCandidates().ToListAsync();
            return new QuoteListing("Random Quotes", PickRandom(quotes, 50), approvedCount, pendingCount);
        }

        if (query.ContainsKey("random"))
        {
            var quotes = await db.Quotes.RandomCandidates().ToListAsync();
            return new QuoteListing("Random Quotes", PickRandom(quotes, 50), approvedCount, pendingCount);
        }

        if (query.ContainsKey("search"))
        {
            var term = query["search"].ToString();
            var sort = ReadInt(query, "sort", 0);
            var show = ReadInt(query, "show", 25);
            var quotes = string.IsNullOrWhiteSpace(term)
                ? []
                : await db.Quotes.Search(term.Trim(), sort, show).ToListAsync();

            return new QuoteListing("Search", quotes, approvedCount, pendingCount, SearchTerm: term, SearchSort: sort, SearchShow: show);
        }

        var quoteNumber = FindBareQuoteNumber(query);
        if (quoteNumber.HasValue)
        {
            var quote = await GetApprovedByNumberAsync(quoteNumber.Value);
            return new QuoteListing($"Quote #{quoteNumber.Value}", quote is null ? [] : [quote], approvedCount, pendingCount);
        }

        return new QuoteListing("Quote Database Home", [], approvedCount, pendingCount);
    }

    public async Task<Quote?> AddPendingQuoteAsync(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        var nextNumber = await db.Quotes.AnyAsync()
            ? await db.Quotes.MaxAsync(quote => quote.Number) + 1
            : 1;

        var quote = new Quote
        {
            Number = nextNumber,
            Body = body.Trim(),
            Score = 0,
            Status = QuoteStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Quotes.Add(quote);
        await db.SaveChangesAsync();
        return quote;
    }

    public async Task<string> VoteAsync(int quoteNumber, VoteDirection direction, string fingerprint)
    {
        var quote = await db.Quotes.FirstOrDefaultAsync(candidate => candidate.Number == quoteNumber && candidate.Status == QuoteStatus.Approved);
        if (quote is null)
        {
            return "Quote not found.";
        }

        var existing = await db.Votes.FirstOrDefaultAsync(vote => vote.QuoteId == quote.Id && vote.Fingerprint == fingerprint);
        if (existing is not null)
        {
            return "You already voted on this quote.";
        }

        quote.Score += (int)direction;
        db.Votes.Add(new Vote
        {
            Quote = quote,
            Direction = direction,
            Fingerprint = fingerprint,
            CreatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return "Your vote has been counted.";
    }

    public async Task<string> FlagAsync(int quoteNumber)
    {
        var quote = await db.Quotes.FirstOrDefaultAsync(candidate => candidate.Number == quoteNumber && candidate.Status == QuoteStatus.Approved);
        if (quote is null)
        {
            return "Quote not found.";
        }

        quote.FlagCount++;
        if (quote.FlagCount >= FlagRemovalThreshold)
        {
            quote.Status = QuoteStatus.Pending;
            quote.ApprovedAtUtc = null;
        }

        await db.SaveChangesAsync();
        return "Quote flagged for review.";
    }

    public static int? FindBareQuoteNumber(IQueryCollection query)
    {
        foreach (var key in query.Keys)
        {
            if (int.TryParse(key, out var quoteNumber))
            {
                return quoteNumber;
            }
        }

        return null;
    }

    public static int ReadInt(IQueryCollection query, string key, int fallback)
    {
        return int.TryParse(query[key], out var value) ? value : fallback;
    }

    private static IReadOnlyList<Quote> PickRandom(IReadOnlyList<Quote> quotes, int count)
    {
        if (quotes.Count == 0)
        {
            return [];
        }

        return quotes
            .OrderBy(_ => Random.Shared.Next())
            .Take(count)
            .ToList();
    }
}
