using System.Text.Json.Serialization;

namespace BashOrg.Web.Data.Seed;

public sealed record SeedQuoteRecord(
    [property: JsonPropertyName("n")] int Number,
    [property: JsonPropertyName("s")] int Score,
    [property: JsonPropertyName("t")] string Text);
