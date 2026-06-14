using BashOrg.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BashOrg.Web.Data;

public static class BashOrgSeeder
{
    public static async Task SeedAsync(BashOrgDbContext db, CancellationToken cancellationToken = default)
    {
        await SeedNewsAsync(db, cancellationToken);
    }

    public static async Task SeedNewsAsync(BashOrgDbContext db, CancellationToken cancellationToken = default)
    {
        if (!await db.NewsItems.AnyAsync(cancellationToken))
        {
            db.NewsItems.AddRange(
                new NewsItem
                {
                    PublishedOn = new DateOnly(2017, 2, 28),
                    Body = "Queue now at zero. Fixed PHP encoding issues that caused some quotes to not be displayed. Changed voting button behavior to popup instead of browsing away. Blocking the popups will not affect your ability to vote.",
                    SortOrder = 0,
                    IsPublished = true
                },
                new NewsItem
                {
                    PublishedOn = new DateOnly(2017, 2, 21),
                    Body = "<h2><a href=\"?latest\">NEW CONTENT ROLLING IN!</a></h2>So, this time we <b>really</b> fixed modding. We also changed the behavior of the \"latest quotes\" function to display the most recently approved quotes, irrespective of the order it was submitted.<br><br>Managers: <a href=\"?search=Ninety\">Ninety</a><br>Moderators: <a href=\"?search=Amanda\">Amanda</a>, <a href=\"?search=vx0\">vx0</a>, <a href=\"?search=kastein\">kastein</a>",
                    SortOrder = 1,
                    IsPublished = true
                });
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
