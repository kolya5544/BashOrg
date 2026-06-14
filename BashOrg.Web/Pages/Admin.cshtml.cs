using System.Security.Claims;
using BashOrg.Web.Data;
using BashOrg.Web.Models;
using BashOrg.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BashOrg.Web.Pages;

public sealed class AdminModel(BashOrgDbContext db, IConfiguration configuration) : PageModel
{
    public IReadOnlyList<NewsItem> News { get; private set; } = [];
    public IReadOnlyList<Quote> PendingQuotes { get; private set; } = [];
    public IReadOnlyList<Quote> FlaggedQuotes { get; private set; } = [];
    public IReadOnlyList<Quote> RemovedQuotes { get; private set; } = [];
    public QuoteListing Counts { get; private set; } = new("Admin", [], 0, 0);
    public string? Message { get; private set; }
    public bool IsAdmin => User.Identity?.IsAuthenticated == true;

    public async Task OnGetAsync()
    {
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostLoginAsync()
    {
        var submitted = Request.Form["password"].ToString();
        var expected = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(expected))
        {
            Message = "Admin password is not configured.";
            await LoadAsync();
            return Page();
        }

        if (!string.Equals(submitted, expected, StringComparison.Ordinal))
        {
            Message = "Login failed.";
            await LoadAsync();
            return Page();
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "admin")],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveNewsAsync()
    {
        if (!IsAdmin)
        {
            return RedirectToPage();
        }

        var id = ReadInt("id");
        var body = Request.Form["body"].ToString().Trim();
        var published = DateOnly.TryParse(Request.Form["publishedOn"], out var publishedOn)
            ? publishedOn
            : DateOnly.FromDateTime(DateTime.UtcNow);
        var sortOrder = ReadInt("sortOrder");
        var isPublished = Request.Form.ContainsKey("isPublished");

        if (string.IsNullOrWhiteSpace(body))
        {
            Message = "News body is required.";
            await LoadAsync();
            return Page();
        }

        var news = id.HasValue
            ? await db.NewsItems.FirstOrDefaultAsync(item => item.Id == id.Value)
            : null;

        if (news is null)
        {
            news = new NewsItem();
            db.NewsItems.Add(news);
        }

        news.PublishedOn = published;
        news.Body = body;
        news.SortOrder = sortOrder ?? 0;
        news.IsPublished = isPublished;
        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteNewsAsync()
    {
        if (!IsAdmin)
        {
            return RedirectToPage();
        }

        var id = ReadInt("id");
        if (id.HasValue)
        {
            var news = await db.NewsItems.FirstOrDefaultAsync(item => item.Id == id.Value);
            if (news is not null)
            {
                db.NewsItems.Remove(news);
                await db.SaveChangesAsync();
            }
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveQuoteAsync()
    {
        await UpdateQuoteAsync(QuoteStatus.Approved, clearFlags: true);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveQuoteAsync()
    {
        await UpdateQuoteAsync(QuoteStatus.Removed, clearFlags: false);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRestoreQuoteAsync()
    {
        await UpdateQuoteAsync(QuoteStatus.Pending, clearFlags: true);
        return RedirectToPage();
    }

    public string QuoteHtml(string value)
    {
        return QuoteTextFormatter.ToHtml(value);
    }

    private async Task UpdateQuoteAsync(QuoteStatus status, bool clearFlags)
    {
        if (!IsAdmin)
        {
            return;
        }

        var id = ReadInt("id");
        if (!id.HasValue)
        {
            return;
        }

        var quote = await db.Quotes.FirstOrDefaultAsync(item => item.Id == id.Value);
        if (quote is null)
        {
            return;
        }

        quote.Status = status;
        if (status == QuoteStatus.Approved)
        {
            quote.ApprovedAtUtc ??= DateTime.UtcNow;
            quote.RemovedAtUtc = null;
        }
        else if (status == QuoteStatus.Removed)
        {
            quote.RemovedAtUtc = DateTime.UtcNow;
        }
        else
        {
            quote.ApprovedAtUtc = null;
            quote.RemovedAtUtc = null;
        }

        if (clearFlags)
        {
            quote.FlagCount = 0;
        }

        await db.SaveChangesAsync();
    }

    private async Task LoadAsync()
    {
        var approved = await db.Quotes.CountAsync(quote => quote.Status == QuoteStatus.Approved);
        var pending = await db.Quotes.CountAsync(quote => quote.Status == QuoteStatus.Pending);
        Counts = new QuoteListing("Admin", [], approved, pending);

        if (!IsAdmin)
        {
            return;
        }

        News = await db.NewsItems
            .OrderByDescending(news => news.PublishedOn)
            .ThenBy(news => news.SortOrder)
            .ToListAsync();
        PendingQuotes = await db.Quotes
            .Where(quote => quote.Status == QuoteStatus.Pending)
            .OrderBy(quote => quote.CreatedAtUtc)
            .Take(50)
            .ToListAsync();
        FlaggedQuotes = await db.Quotes
            .Where(quote => quote.Status == QuoteStatus.Approved && quote.FlagCount > 0)
            .OrderByDescending(quote => quote.FlagCount)
            .Take(50)
            .ToListAsync();
        RemovedQuotes = await db.Quotes
            .Where(quote => quote.Status == QuoteStatus.Removed)
            .OrderByDescending(quote => quote.RemovedAtUtc)
            .Take(50)
            .ToListAsync();
    }

    private int? ReadInt(string key)
    {
        return int.TryParse(Request.Form[key], out var value) ? value : null;
    }
}
