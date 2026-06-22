using System.Text.Json;
using BashOrg.Web.Services;

namespace BashOrg.Tests;

public sealed class SeedFilesTests
{
    [Fact]
    public void Manifest_References_Existing_Jsonl_Chunks()
    {
        var seedRoot = SeedRoot();
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(seedRoot, "manifest.json")));

        var chunks = manifest.RootElement.GetProperty("chunks").EnumerateArray().ToList();

        Assert.Equal(21094, manifest.RootElement.GetProperty("count").GetInt32());
        Assert.NotEmpty(chunks);
        foreach (var chunk in chunks)
        {
            var file = chunk.GetProperty("file").GetString()!.Replace('/', Path.DirectorySeparatorChar);
            Assert.True(File.Exists(Path.Combine(seedRoot, file)), file);
        }
    }

    [Fact]
    public void Quote_Seed_Records_Use_Compact_Keys()
    {
        var firstChunk = Path.Combine(SeedRoot(), "quotes", "000000-009999.jsonl");
        var firstLine = File.ReadLines(firstChunk).First();
        using var quote = JsonDocument.Parse(firstLine);
        var keys = quote.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray();

        Assert.Equal(["n", "s", "t"], keys);
        Assert.DoesNotContain("lol", firstLine, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("rating", firstLine, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cont", firstLine, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Damaged_Source_Quote_Drops_Paywall_Marker()
    {
        var firstChunk = Path.Combine(SeedRoot(), "quotes", "000000-009999.jsonl");
        var quote17 = File.ReadLines(firstChunk).First(line => line.StartsWith("{\"n\":17,", StringComparison.Ordinal));

        Assert.DoesNotContain("PLZ PAY", quote17, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("How did you get into emulation?", quote17, StringComparison.Ordinal);
        Assert.Contains("Well, it started when som...", quote17, StringComparison.Ordinal);
    }

    [Fact]
    public void Recovered_Multiline_Quote_Preserves_Line_Breaks()
    {
        var chunk = Path.Combine(SeedRoot(), "quotes", "960000-969999.jsonl");
        var line = File.ReadLines(chunk).First(line => line.StartsWith("{\"n\":966459,", StringComparison.Ordinal));
        using var quote = JsonDocument.Parse(line);
        var text = quote.RootElement.GetProperty("t").GetString()!;
        var html = QuoteTextFormatter.ToHtml(text);

        Assert.Contains("\n\n<Voct> and then the video got taken down", text, StringComparison.Ordinal);
        Assert.Contains("\n&lt;Voct&gt; and then the video got taken down", html, StringComparison.Ordinal);
        Assert.DoesNotContain("\n\n&lt;Voct&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<br>", html, StringComparison.OrdinalIgnoreCase);
    }

    private static string SeedRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "BashOrg.Web", "Data", "Seed");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not find BashOrg.Web/Data/Seed.");
    }
}
