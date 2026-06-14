using System.Text.Json;
using BashOrg.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BashOrg.Web.Data.Seed;

public sealed class QuoteSeedImporter(BashOrgDbContext db, IWebHostEnvironment environment, ILogger<QuoteSeedImporter> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task ImportIfNeededAsync(CancellationToken cancellationToken = default)
    {
        var seedRoot = Path.Combine(environment.ContentRootPath, "Data", "Seed");
        var manifestPath = Path.Combine(seedRoot, "manifest.json");
        if (!File.Exists(manifestPath))
        {
            logger.LogWarning("No quote seed manifest found at {ManifestPath}; only dynamic news will be seeded.", manifestPath);
            await BashOrgSeeder.SeedAsync(db, cancellationToken);
            return;
        }

        var manifest = JsonSerializer.Deserialize<SeedManifest>(await File.ReadAllTextAsync(manifestPath, cancellationToken), JsonOptions)
            ?? throw new InvalidOperationException("Seed manifest could not be read.");
        var seedKey = $"{manifest.Version}:{manifest.SourceSha256}";

        var alreadyImported = await db.Database.SqlQueryRaw<int>(
            "SELECT 1 AS \"Value\" FROM seed_imports WHERE seed_key = {0} LIMIT 1",
            seedKey).AnyAsync(cancellationToken);
        if (alreadyImported)
        {
            await BashOrgSeeder.SeedNewsAsync(db, cancellationToken);
            return;
        }

        var importedCount = 0;
        foreach (var chunk in manifest.Chunks.OrderBy(chunk => chunk.MinId))
        {
            var chunkPath = Path.Combine(seedRoot, chunk.File.Replace('/', Path.DirectorySeparatorChar));
            importedCount += await ImportChunkAsync(chunkPath, cancellationToken);
        }

        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO seed_imports (seed_key, source_sha256, version, imported_count, imported_at_utc) VALUES ({0}, {1}, {2}, {3}, {4})",
            seedKey,
            manifest.SourceSha256,
            manifest.Version,
            importedCount,
            DateTime.UtcNow);
        await BashOrgSeeder.SeedNewsAsync(db, cancellationToken);
    }

    private async Task<int> ImportChunkAsync(string path, CancellationToken cancellationToken)
    {
        var records = new List<SeedQuoteRecord>();
        await foreach (var line in File.ReadLinesAsync(path, cancellationToken))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var record = JsonSerializer.Deserialize<SeedQuoteRecord>(line, JsonOptions);
            if (record is not null)
            {
                records.Add(record);
            }
        }

        var importedCount = 0;
        foreach (var batch in records.Chunk(500))
        {
            var numbers = batch.Select(record => record.Number).ToArray();
            var existing = await db.Quotes
                .Where(quote => numbers.Contains(quote.Number))
                .ToDictionaryAsync(quote => quote.Number, cancellationToken);

            foreach (var record in batch)
            {
                if (existing.TryGetValue(record.Number, out var quote))
                {
                    quote.Body = record.Text;
                    quote.Score = record.Score;
                    quote.Status = QuoteStatus.Approved;
                    quote.ApprovedAtUtc ??= DateTime.UtcNow;
                    quote.RemovedAtUtc = null;
                }
                else
                {
                    db.Quotes.Add(new Quote
                    {
                        Number = record.Number,
                        Body = record.Text,
                        Score = record.Score,
                        Status = QuoteStatus.Approved,
                        CreatedAtUtc = DateTime.UtcNow,
                        ApprovedAtUtc = DateTime.UtcNow
                    });
                }

                importedCount++;
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        return importedCount;
    }
}
