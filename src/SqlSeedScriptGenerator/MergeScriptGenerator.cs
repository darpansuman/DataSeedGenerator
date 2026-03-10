using System.Text;

namespace SqlSeedScriptGenerator;

public static class MergeScriptGenerator
{
    private static readonly HashSet<string> StringTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "char", "nchar", "varchar", "nvarchar", "text", "ntext"
    };

    private static readonly HashSet<string> IntegerTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "tinyint", "smallint", "int", "bigint"
    };

    private static readonly HashSet<string> DecimalTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "decimal", "numeric", "money", "smallmoney", "float", "real"
    };

    private static readonly HashSet<string> DateTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "date", "datetime", "datetime2", "smalldatetime", "datetimeoffset", "time"
    };

    public static string Generate(MergeScriptRequest request)
    {
        if (request.SourceRows.Count == 0)
        {
            throw new InvalidOperationException("No source rows were provided.");
        }

        var first = request.SourceRows[0];
        var columns = first.Columns;

        foreach (var row in request.SourceRows)
        {
            if (row.Columns.Count != columns.Count || !row.Columns.SequenceEqual(columns, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("All INSERT statements must have the same column list.");
            }
        }

        var sourceAliasColumns = string.Join(", ", columns);
        var valuesBlock = string.Join(",\n        ", request.SourceRows.Select(r => $"({string.Join(",", r.Values)})"));
        var holdLock = request.IncludeHoldLock ? " WITH (HOLDLOCK)" : string.Empty;

        var updateColumns = columns
            .Where(c => !c.Equals(request.MatchColumn, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var updatePredicate = string.Join(" OR\n        ", updateColumns.Select(c => BuildChangedPredicate(c, request.ColumnMetadataByName)));
        var updateSet = string.Join(",\n        ", updateColumns.Select(c => $"target.{c} = source.{c}"));
        var insertColumns = string.Join(", ", columns);
        var insertValues = string.Join(", ", columns.Select(c => $"source.{c}"));

        var sb = new StringBuilder();

        sb.AppendLine("BEGIN TRY");

        if (request.UseIdentityInsert)
        {
            sb.AppendLine($"    SET IDENTITY_INSERT {request.TargetTable} ON;");
            sb.AppendLine($"    DECLARE @MaxID INT;");
            sb.AppendLine($"    SELECT @MaxID = ISNULL(MAX({request.IdentityColumn}), 0) FROM {request.TargetTable};");
            sb.AppendLine($"    DBCC CHECKIDENT ('{request.TargetTable}', RESEED, @MaxID);");
            sb.AppendLine();
        }

        sb.AppendLine("    BEGIN TRAN;");
        sb.AppendLine();
        sb.AppendLine($"    MERGE {request.TargetTable}{holdLock} AS target");
        sb.AppendLine("    USING (");
        sb.AppendLine("        VALUES");
        sb.AppendLine($"        {valuesBlock}");
        sb.AppendLine($"    ) AS source ({sourceAliasColumns})");
        sb.AppendLine($"        ON target.{request.MatchColumn} = source.{request.MatchColumn}");
        sb.AppendLine();

        if (updateColumns.Count > 0)
        {
            sb.AppendLine("    WHEN MATCHED AND (");
            sb.AppendLine($"        {updatePredicate}");
            sb.AppendLine("    )");
            sb.AppendLine("    THEN UPDATE SET");
            sb.AppendLine($"        {updateSet}");
            sb.AppendLine();
        }

        sb.AppendLine("    WHEN NOT MATCHED BY TARGET THEN");
        sb.AppendLine($"        INSERT ({insertColumns})");
        sb.AppendLine($"        VALUES ({insertValues});");
        sb.AppendLine();
        sb.AppendLine("    COMMIT TRAN;");
        sb.AppendLine();

        if (request.UseIdentityInsert)
        {
            sb.AppendLine($"    SET IDENTITY_INSERT {request.TargetTable} OFF;");
        }

        sb.AppendLine("END TRY");
        sb.AppendLine("BEGIN CATCH");
        sb.AppendLine("    IF @@TRANCOUNT > 0");
        sb.AppendLine("        ROLLBACK TRAN;");
        sb.AppendLine();

        if (request.UseIdentityInsert)
        {
            sb.AppendLine("    BEGIN TRY");
            sb.AppendLine($"        SET IDENTITY_INSERT {request.TargetTable} OFF;");
            sb.AppendLine("    END TRY");
            sb.AppendLine("    BEGIN CATCH");
            sb.AppendLine("    END CATCH;");
            sb.AppendLine();
        }

        sb.AppendLine("    THROW;");
        sb.AppendLine("END CATCH;");

        return sb.ToString();
    }

    private static string BuildChangedPredicate(string column, IReadOnlyDictionary<string, ColumnMetadata> metadataByName)
    {
        var normalizedColumn = SqlServerMetadataReader.NormalizeIdentifier(column);

        if (!metadataByName.TryGetValue(normalizedColumn, out var metadata))
        {
            return BuildFallbackPredicate(column);
        }

        var type = metadata.SqlTypeName;

        if (StringTypes.Contains(type))
        {
            return $"ISNULL(target.{column}, N'') <> ISNULL(source.{column}, N'')";
        }

        if (IntegerTypes.Contains(type) || DecimalTypes.Contains(type) || DateTypes.Contains(type) ||
            type.Equals("bit", StringComparison.OrdinalIgnoreCase) ||
            type.Equals("uniqueidentifier", StringComparison.OrdinalIgnoreCase))
        {
            return BuildNullAwareTypedComparison(column);
        }

        return BuildFallbackPredicate(column);
    }

    private static string BuildNullAwareTypedComparison(string column)
    {
        return $"(target.{column} <> source.{column} OR (target.{column} IS NULL AND source.{column} IS NOT NULL) OR (target.{column} IS NOT NULL AND source.{column} IS NULL))";
    }

    private static string BuildFallbackPredicate(string column)
    {
        return $"ISNULL(CONVERT(NVARCHAR(MAX), target.{column}), N'') <> ISNULL(CONVERT(NVARCHAR(MAX), source.{column}), N'')";
    }
}
