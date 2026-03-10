namespace SqlSeedScriptGenerator;

public sealed class MergeScriptRequest
{
    public required string TargetTable { get; init; }
    public required string IdentityColumn { get; init; }
    public required string MatchColumn { get; init; }
    public required bool UseIdentityInsert { get; init; }
    public required bool IncludeHoldLock { get; init; }
    public required IReadOnlyList<InsertStatement> SourceRows { get; init; }
    public required IReadOnlyDictionary<string, ColumnMetadata> ColumnMetadataByName { get; init; }
}
