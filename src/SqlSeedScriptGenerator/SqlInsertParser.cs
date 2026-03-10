using System.Text;

namespace SqlSeedScriptGenerator;

public static class SqlInsertParser
{
    private const string InsertIntoKeyword = "INSERT INTO";
    private const string ValuesKeyword = "VALUES";

    public static IReadOnlyList<InsertStatement> Parse(string sql)
    {
        var result = new List<InsertStatement>();
        var index = 0;

        while (index < sql.Length)
        {
            var insertIndex = sql.IndexOf(InsertIntoKeyword, index, StringComparison.OrdinalIgnoreCase);
            if (insertIndex < 0)
            {
                break;
            }

            var columnsOpenParenIndex = sql.IndexOf('(', insertIndex);
            if (columnsOpenParenIndex < 0)
            {
                break;
            }

            var columnsCloseParenIndex = FindMatchingParen(sql, columnsOpenParenIndex);
            if (columnsCloseParenIndex < 0)
            {
                throw new InvalidOperationException("Malformed INSERT statement: could not find closing ')' for column list.");
            }

            var valuesKeywordIndex = sql.IndexOf(ValuesKeyword, columnsCloseParenIndex, StringComparison.OrdinalIgnoreCase);
            if (valuesKeywordIndex < 0)
            {
                throw new InvalidOperationException("Malformed INSERT statement: missing VALUES keyword.");
            }

            var valuesOpenParenIndex = sql.IndexOf('(', valuesKeywordIndex);
            if (valuesOpenParenIndex < 0)
            {
                throw new InvalidOperationException("Malformed INSERT statement: could not find opening '(' for VALUES clause.");
            }

            var valuesCloseParenIndex = FindMatchingParen(sql, valuesOpenParenIndex);
            if (valuesCloseParenIndex < 0)
            {
                throw new InvalidOperationException("Malformed INSERT statement: could not find closing ')' for VALUES clause.");
            }

            var columnsText = sql[(columnsOpenParenIndex + 1)..columnsCloseParenIndex];
            var valuesText = sql[(valuesOpenParenIndex + 1)..valuesCloseParenIndex];

            var columns = SplitSqlList(columnsText);
            var values = SplitSqlList(valuesText);

            if (columns.Count != values.Count)
            {
                throw new InvalidOperationException(
                    $"Column count ({columns.Count}) does not match value count ({values.Count}) for statement starting at index {insertIndex}.");
            }

            result.Add(new InsertStatement
            {
                Columns = columns,
                Values = values
            });

            index = valuesCloseParenIndex + 1;
        }

        return result;
    }

    private static int FindMatchingParen(string input, int openParenIndex)
    {
        var inString = false;
        var depth = 0;

        for (var i = openParenIndex; i < input.Length; i++)
        {
            var ch = input[i];
            var next = i + 1 < input.Length ? input[i + 1] : '\0';

            if (ch == '\'')
            {
                if (inString && next == '\'')
                {
                    i++;
                    continue;
                }

                inString = !inString;
                continue;
            }

            if (inString)
            {
                continue;
            }

            if (ch == '(')
            {
                depth++;
                continue;
            }

            if (ch == ')')
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static IReadOnlyList<string> SplitSqlList(string input)
    {
        var items = new List<string>();
        var current = new StringBuilder();
        var inString = false;
        var parenthesisDepth = 0;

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
                if (parenthesisDepth > 0)
                {
                    current.Append(ch);
                    continue;
                }

                items.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }

            if (!inString && ch == '(')
            {
                parenthesisDepth++;
                current.Append(ch);
                continue;
            }

            if (!inString && ch == ')' && parenthesisDepth > 0)
            {
                parenthesisDepth--;
                current.Append(ch);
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
