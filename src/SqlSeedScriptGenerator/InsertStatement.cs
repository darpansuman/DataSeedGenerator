namespace SqlSeedScriptGenerator;

public sealed class InsertStatement
{
    public required IReadOnlyList<string> Columns { get; init; }
    public required IReadOnlyList<string> Values { get; init; }
}
