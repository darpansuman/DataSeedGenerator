namespace SqlSeedScriptGenerator;

public sealed class ColumnMetadata
{
    public required string Name { get; init; }
    public required string SqlTypeName { get; init; }
    public required bool IsIdentity { get; init; }
}
