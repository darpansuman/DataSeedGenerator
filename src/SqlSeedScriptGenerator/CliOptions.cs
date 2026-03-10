namespace SqlSeedScriptGenerator;

public sealed class CliOptions
{
    public required string InputFilePath { get; init; }
    public required string OutputFilePath { get; init; }
    public required string TargetTable { get; init; }
    public required string IdentityColumn { get; init; }
    public required string MatchColumn { get; init; }
    public required string ConnectionString { get; init; }
    public bool UseIdentityInsert { get; init; }
    public bool IncludeHoldLock { get; init; }
    public bool ShowHelp { get; init; }

    public static string HelpText => @"
SQL Seed Script Generator

Usage:
  dotnet run --project src/SqlSeedScriptGenerator -- \
    --input ""C:\Exports\NotificationTemplate.sql"" \
    --output ""C:\Exports\NotificationTemplate_Merge.sql"" \
    --table ""subscriptioncommunication.dbo.NotificationTemplate"" \
    --connection-string ""Server=.;Database=subscriptioncommunication;Trusted_Connection=True;TrustServerCertificate=True;"" \
    --identity-column ""Id"" \
    --match-column ""Id"" \
    --identity-insert false \
    --holdlock true

Options:
  --input               Path to the source .sql file containing INSERT statements.
  --output              Path to the generated .sql file.
  --table               Fully qualified table name. (schema.table or db.schema.table)
  --connection-string   SQL Server connection string used to read metadata.
  --identity-column     Identity column name. Default: Id
  --match-column        Column used in MERGE ON clause. Default: Id
  --identity-insert     true/false. Optional override; auto-enabled when identity metadata is detected. Default: false
  --holdlock            true/false. Default: true
  --help                Show help.
";

    public static CliOptions Parse(string[] args)
    {
        if (args.Length == 0 || args.Any(a => a.Equals("--help", StringComparison.OrdinalIgnoreCase)))
        {
            return new CliOptions
            {
                InputFilePath = string.Empty,
                OutputFilePath = string.Empty,
                TargetTable = string.Empty,
                ConnectionString = string.Empty,
                IdentityColumn = "Id",
                MatchColumn = "Id",
                UseIdentityInsert = false,
                IncludeHoldLock = true,
                ShowHelp = true
            };
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var key = args[i][2..];
            var hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
            var value = hasValue ? args[++i] : "true";
            values[key] = value;
        }

        static string Require(Dictionary<string, string> values, string key)
            => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
                ? value
                : throw new ArgumentException($"Missing required argument --{key}");

        static bool GetBool(Dictionary<string, string> values, string key, bool defaultValue)
            => values.TryGetValue(key, out var value) ? bool.Parse(value) : defaultValue;

        return new CliOptions
        {
            InputFilePath = Require(values, "input"),
            OutputFilePath = Require(values, "output"),
            TargetTable = Require(values, "table"),
            ConnectionString = Require(values, "connection-string"),
            IdentityColumn = values.GetValueOrDefault("identity-column") ?? "Id",
            MatchColumn = values.GetValueOrDefault("match-column") ?? "Id",
            UseIdentityInsert = GetBool(values, "identity-insert", false),
            IncludeHoldLock = GetBool(values, "holdlock", true),
            ShowHelp = false
        };
    }
}
