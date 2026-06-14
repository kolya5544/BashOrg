using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BashOrg.Web.Data;
using BashOrg.Web.Models;
using BashOrg.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BashOrg.Web.Pages;

public sealed partial class IndexModel(QuoteService quotes, BashOrgDbContext db) : PageModel
{
    public QuoteListing Listing { get; private set; } = new("Quote Database Home", [], 0, 0);
    public IReadOnlyList<NewsItem> News { get; private set; } = [];
    public string? VoteMessage { get; private set; }
    public bool ShowAddForm { get; private set; }
    public string NewQuote { get; private set; } = "";
    public string? PreviewQuote { get; private set; }
    public string? AddMessage { get; private set; }

    public bool IsHome => Listing.Title == "Quote Database Home" && !ShowAddForm && VoteMessage is null;
    public bool IsSearch => Listing.Title == "Search";
    public bool IsBrowse => Listing.Title == "Browse Quotes";

    public async Task<IActionResult> OnGetAsync()
    {
        if (Request.Query.ContainsKey("admin"))
        {
            return RedirectToPage("/Admin");
        }

        if (int.TryParse(Request.Query["quote"], out var requestedQuote))
        {
            return Redirect($"/?{requestedQuote}");
        }

        if (Request.Query.ContainsKey("rox") && int.TryParse(Request.Query["rox"], out var upNumber))
        {
            VoteMessage = await quotes.VoteAsync(upNumber, VoteDirection.Up, Fingerprint());
            await LoadCountsAsync("Vote");
            return Page();
        }

        if (Request.Query.ContainsKey("sox") && int.TryParse(Request.Query["sox"], out var downNumber))
        {
            VoteMessage = await quotes.VoteAsync(downNumber, VoteDirection.Down, Fingerprint());
            await LoadCountsAsync("Vote");
            return Page();
        }

        if (Request.Query.ContainsKey("sux") && int.TryParse(Request.Query["sux"], out var flagNumber))
        {
            VoteMessage = await quotes.FlagAsync(flagNumber);
            await LoadCountsAsync("Flag Quote");
            return Page();
        }

        if (Request.Query.ContainsKey("add"))
        {
            ShowAddForm = true;
            await LoadCountsAsync("Add a Quote");
            return Page();
        }

        Listing = await quotes.BuildListingAsync(Request.Query);
        if (IsHome)
        {
            News = await db.NewsItems
                .Where(news => news.IsPublished)
                .OrderByDescending(news => news.PublishedOn)
                .ThenBy(news => news.SortOrder)
                .ToListAsync();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Request.Query.ContainsKey("add"))
        {
            return RedirectToPage();
        }

        NewQuote = NormalizeQuote(Request.Form["newquote"].ToString(), Request.Form.ContainsKey("strip"));
        ShowAddForm = true;

        if (Request.Form.ContainsKey("submit2"))
        {
            PreviewQuote = NewQuote;
            await LoadCountsAsync("Add a Quote");
            return Page();
        }

        var quote = await quotes.AddPendingQuoteAsync(NewQuote);
        AddMessage = quote is null
            ? "No quote submitted."
            : $"Quote #{quote.Number} submitted for review.";
        NewQuote = "";
        await LoadCountsAsync("Add a Quote");
        return Page();
    }

    public string QuoteHtml(string value)
    {
        return QuoteTextFormatter.ToHtml(value);
    }

    public string ScoreColor(int score)
    {
        return score < 0 ? "red" : "green";
    }

    private async Task LoadCountsAsync(string title)
    {
        var approvedCount = await db.Quotes.CountAsync(quote => quote.Status == QuoteStatus.Approved);
        var pendingCount = await db.Quotes.CountAsync(quote => quote.Status == QuoteStatus.Pending);
        Listing = new QuoteListing(title, [], approvedCount, pendingCount);
    }

    private string Fingerprint()
    {
        var source = $"{HttpContext.Connection.RemoteIpAddress}|{Request.Headers.UserAgent}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        return Convert.ToHexString(bytes);
    }

    private static string NormalizeQuote(string value, bool strip)
    {
        var normalized = value.Replace("\r\n", "\n").Replace("\r", "\n").Trim();
        if (!strip)
        {
            return normalized;
        }

        var lines = normalized
            .Split('\n')
            .Select(line => TimestampPrefix().Replace(line.TrimEnd(), ""));
        return string.Join('\n', lines).Trim();
    }

    [GeneratedRegex(@"^\s*(\[\d{1,2}:\d{2}(:\d{2})?\]\s*|\d{1,2}:\d{2}\s+)")]
    private static partial Regex TimestampPrefix();
}
