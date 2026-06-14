namespace BashOrg.Web.Data.Seed;

public sealed class SeedManifest
{
    public int Version { get; set; } = 1;
    public string SourceFile { get; set; } = "";
    public string SourceSha256 { get; set; } = "";
    public DateTime GeneratedAtUtc { get; set; }
    public int Count { get; set; }
    public int MinId { get; set; }
    public int MaxId { get; set; }
    public int ChunkSize { get; set; }
    public List<SeedChunkManifest> Chunks { get; set; } = [];
    public List<SeedIssue> Broken { get; set; } = [];
    public SeedCompletenessAudit Completeness { get; set; } = new();
}

public sealed class SeedChunkManifest
{
    public string File { get; set; } = "";
    public int MinId { get; set; }
    public int MaxId { get; set; }
    public int Count { get; set; }
}

public sealed class SeedIssue
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Detail { get; set; } = "";
}

public sealed class SeedCompletenessAudit
{
    public string IdGapPolicy { get; set; } = "Sparse ids are expected; numeric gaps are not treated as missing quotes.";
    public int Archived2022ApprovedCount { get; set; } = 21096;
    public int LocalApprovedCountDelta { get; set; }
    public int MaxKnownArchivedId { get; set; } = 966506;
    public List<int> KnownPostSnapshotIdsMissingLocally { get; set; } = [];
    public string RecoveryPolicy { get; set; } = "Recover broken local records and proven post-snapshot approved ids from WebArchive when reachable.";
}
