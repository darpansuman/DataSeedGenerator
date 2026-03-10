using System.Text;

namespace SqlSeedScriptGenerator;

public static class App
{
    public static int Run(string[] args)
    {
        var options = CliOptions.Parse(args);

        if (options.ShowHelp)
        {
            Console.WriteLine(CliOptions.HelpText);
            return 0;
        }

        var inputSql = File.ReadAllText(options.InputFilePath);
        var insertStatements = SqlInsertParser.Parse(inputSql);

        if (insertStatements.Count == 0)
        {
            Console.WriteLine("No INSERT statements were found in the input file.");
            return 1;
        }

        var metadataByColumn = SqlServerMetadataReader.ReadColumnMetadata(
            options.ConnectionString,
            options.TargetTable,
            insertStatements[0].Columns
                .Concat(new[] { options.IdentityColumn })
                .ToArray());

        var normalizedIdentityColumn = SqlServerMetadataReader.NormalizeIdentifier(options.IdentityColumn);
        var identityColumnIsIdentity = metadataByColumn.TryGetValue(normalizedIdentityColumn, out var identityMetadata)
            && identityMetadata.IsIdentity;

        var useIdentityInsert = options.UseIdentityInsert || identityColumnIsIdentity;

        var script = MergeScriptGenerator.Generate(new MergeScriptRequest
        {
            TargetTable = options.TargetTable,
            IdentityColumn = options.IdentityColumn,
            MatchColumn = options.MatchColumn,
            UseIdentityInsert = useIdentityInsert,
            IncludeHoldLock = options.IncludeHoldLock,
            SourceRows = insertStatements,
            ColumnMetadataByName = metadataByColumn
        });

        File.WriteAllText(options.OutputFilePath, script, Encoding.UTF8);

        Console.WriteLine($"Generated MERGE seed script: {options.OutputFilePath}");
        Console.WriteLine($"Parsed rows: {insertStatements.Count}");
        Console.WriteLine($"Target table: {options.TargetTable}");
        Console.WriteLine($"Metadata columns resolved: {metadataByColumn.Count}");
        Console.WriteLine($"Identity column is identity: {identityColumnIsIdentity}");
        Console.WriteLine($"Using IDENTITY_INSERT: {useIdentityInsert}");

        return 0;
    }
}
