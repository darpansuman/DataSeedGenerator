using Microsoft.Data.SqlClient;

namespace SqlSeedScriptGenerator;

public static class SqlServerMetadataReader
{
    public static IReadOnlyDictionary<string, ColumnMetadata> ReadColumnMetadata(
        string connectionString,
        string targetTable,
        IReadOnlyList<string> columnsToResolve)
    {
        var tableRef = SqlTableReference.Parse(targetTable);
        var requestedNames = new HashSet<string>(columnsToResolve.Select(NormalizeIdentifier), StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, ColumnMetadata>(StringComparer.OrdinalIgnoreCase);

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        var commandText = @"
SELECT
    c.name AS ColumnName,
    ty.name AS SqlTypeName,
    c.is_identity AS IsIdentity
FROM sys.columns c
INNER JOIN sys.types ty ON ty.user_type_id = c.user_type_id
INNER JOIN sys.tables t ON t.object_id = c.object_id
INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE s.name = @schemaName
  AND t.name = @tableName
ORDER BY c.column_id;";

        using var command = new SqlCommand(commandText, connection);
        command.Parameters.AddWithValue("@schemaName", tableRef.SchemaName);
        command.Parameters.AddWithValue("@tableName", tableRef.TableName);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var name = reader.GetString(0);
            var normalized = NormalizeIdentifier(name);
            if (!requestedNames.Contains(normalized))
            {
                continue;
            }

            result[normalized] = new ColumnMetadata
            {
                Name = name,
                SqlTypeName = reader.GetString(1),
                IsIdentity = reader.GetBoolean(2)
            };
        }

        return result;
    }

    public static string NormalizeIdentifier(string value)
    {
        var trimmed = value.Trim();

        if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal) && trimmed.Length >= 2)
        {
            return trimmed[1..^1];
        }

        if (trimmed.StartsWith("\"", StringComparison.Ordinal) && trimmed.EndsWith("\"", StringComparison.Ordinal) && trimmed.Length >= 2)
        {
            return trimmed[1..^1];
        }

        return trimmed;
    }
}

public sealed class SqlTableReference
{
    public required string SchemaName { get; init; }
    public required string TableName { get; init; }

    public static SqlTableReference Parse(string value)
    {
        var parts = value
            .Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(SqlServerMetadataReader.NormalizeIdentifier)
            .ToArray();

        return parts.Length switch
        {
            2 => new SqlTableReference { SchemaName = parts[0], TableName = parts[1] },
            3 => new SqlTableReference { SchemaName = parts[1], TableName = parts[2] },
            _ => throw new ArgumentException("Table must be in schema.table or db.schema.table format.")
        };
    }
}
