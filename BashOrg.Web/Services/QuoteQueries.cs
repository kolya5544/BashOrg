using BashOrg.Web.Models;

namespace BashOrg.Web.Services;

public static class QuoteQueries
{
    public const int PageSize = 50;

    public static IQueryable<Quote> Approved(this IQueryable<Quote> quotes)
    {
        return quotes.Where(quote => quote.Status == QuoteStatus.Approved);
    }

    public static IQueryable<Quote> Latest(this IQueryable<Quote> quotes)
    {
        return quotes.Approved()
            .OrderByDescending(quote => quote.ApprovedAtUtc)
            .ThenByDescending(quote => quote.Number)
            .Take(PageSize);
    }

    public static IQueryable<Quote> BrowsePage(this IQueryable<Quote> quotes, int page)
    {
        return quotes.Approved()
            .OrderBy(quote => quote.Number)
            .Skip((Math.Max(page, 1) - 1) * PageSize)
            .Take(PageSize);
    }

    public static IQueryable<Quote> TopRange(this IQueryable<Quote> quotes, int skip)
    {
        return quotes.Approved()
            .OrderByDescending(quote => quote.Score)
            .ThenBy(quote => quote.Number)
            .Skip(skip)
            .Take(100);
    }

    public static IQueryable<Quote> PositiveRandomCandidates(this IQueryable<Quote> quotes)
    {
        return quotes.Approved().Where(quote => quote.Score > 0);
    }

    public static IQueryable<Quote> RandomCandidates(this IQueryable<Quote> quotes)
    {
        return quotes.Approved();
    }

    public static IQueryable<Quote> Search(this IQueryable<Quote> quotes, string term, int sort, int show)
    {
        var normalizedShow = Math.Clamp(show, 10, 100);
        var query = quotes.Approved().Where(quote => quote.Body.ToLower().Contains(term.ToLower()));

        query = sort == 1
            ? query.OrderBy(quote => quote.Number)
            : query.OrderByDescending(quote => quote.Score).ThenBy(quote => quote.Number);

        return query.Take(normalizedShow);
    }
}
