using System.Text;
using System.Text.RegularExpressions;

namespace SqlSeedScriptGenerator;

public static class SqlInsertParser
{
    private static readonly Regex InsertRegex = new(
        @"INSERT\s+INTO\s+(?<table>[^\(]+)\((?<columns>[^\)]+)\)\s+VALUES\s*\((?<values>.*?)\)\s*;",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    public static IReadOnlyList<InsertStatement> Parse(string sql)
    {
        var matches = InsertRegex.Matches(sql);
        var result = new List<InsertStatement>();

        foreach (Match match in matches)
        {
            var columnsText = match.Groups["columns"].Value;
            var valuesText = match.Groups["values"].Value;

            var columns = SplitSqlList(columnsText);
            var values = SplitSqlList(valuesText);

            if (columns.Count != values.Count)
            {
                throw new InvalidOperationException(
                    $"Column count ({columns.Count}) does not match value count ({values.Count}) for statement: {match.Value}");
            }

            result.Add(new InsertStatement
            {
                Columns = columns,
                Values = values
            });
        }

        return result;
    }

    private static IReadOnlyList<string> SplitSqlList(string input)
    {
        var items = new List<string>();
        var current = new StringBuilder();
        var inString = false;

        for (var i = 0; i < input.Length; i++)
        {
            var ch = input[i];
            var next = i + 1 < input.Length ? input[i + 1] : '\0';

            if (ch == '\'')
            {
                current.Append(ch);

                if (inString && next == '\'')
                {
                    current.Append(next);
                    i++;
                    continue;
                }

                inString = !inString;
                continue;
            }

            if (ch == ',' && !inString)
            {
                items.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }

            current.Append(ch);
        }

        if (current.Length > 0)
        {
            items.Add(current.ToString().Trim());
        }

        return items;
    }
}
