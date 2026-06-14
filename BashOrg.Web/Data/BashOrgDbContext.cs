using BashOrg.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BashOrg.Web.Data;

public sealed class BashOrgDbContext(DbContextOptions<BashOrgDbContext> options) : DbContext(options)
{
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Vote> Votes => Set<Vote>();
    public DbSet<NewsItem> NewsItems => Set<NewsItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Quote>(entity =>
        {
            entity.ToTable("quotes");
            entity.HasKey(quote => quote.Id);
            entity.Property(quote => quote.Id).HasColumnName("id");
            entity.Property(quote => quote.Number).HasColumnName("number");
            entity.Property(quote => quote.Body).HasColumnName("body");
            entity.Property(quote => quote.Score).HasColumnName("score");
            entity.Property(quote => quote.Status).HasColumnName("status").HasConversion<int>();
            entity.Property(quote => quote.CreatedAtUtc).HasColumnName("created_at_utc");
            entity.Property(quote => quote.ApprovedAtUtc).HasColumnName("approved_at_utc");
            entity.Property(quote => quote.FlagCount).HasColumnName("flag_count");
            entity.Property(quote => quote.RemovedAtUtc).HasColumnName("removed_at_utc");
            entity.HasIndex(quote => quote.Number).IsUnique();
            entity.HasIndex(quote => new { quote.Status, quote.ApprovedAtUtc });
            entity.HasIndex(quote => new { quote.Status, quote.Score });
        });

        modelBuilder.Entity<Vote>(entity =>
        {
            entity.ToTable("votes");
            entity.HasKey(vote => vote.Id);
            entity.Property(vote => vote.Id).HasColumnName("id");
            entity.Property(vote => vote.QuoteId).HasColumnName("quote_id");
            entity.Property(vote => vote.Direction).HasColumnName("direction").HasConversion<int>();
            entity.Property(vote => vote.Fingerprint).HasColumnName("fingerprint").HasMaxLength(128);
            entity.Property(vote => vote.CreatedAtUtc).HasColumnName("created_at_utc");
            entity.HasOne(vote => vote.Quote).WithMany().HasForeignKey(vote => vote.QuoteId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(vote => new { vote.QuoteId, vote.Fingerprint }).IsUnique();
        });

        modelBuilder.Entity<NewsItem>(entity =>
        {
            entity.ToTable("news_items");
            entity.HasKey(news => news.Id);
            entity.Property(news => news.Id).HasColumnName("id");
            entity.Property(news => news.PublishedOn).HasColumnName("published_on");
            entity.Property(news => news.Body).HasColumnName("body");
            entity.Property(news => news.SortOrder).HasColumnName("sort_order");
            entity.Property(news => news.IsPublished).HasColumnName("is_published");
            entity.HasIndex(news => new { news.IsPublished, news.PublishedOn, news.SortOrder });
        });
    }
}
