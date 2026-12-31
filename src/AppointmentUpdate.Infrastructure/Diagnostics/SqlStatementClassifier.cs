using System.Text.RegularExpressions;

namespace AppointmentUpdate.Infrastructure.Diagnostics;

public static partial class SqlStatementClassifier
{
    public static int CountSelectStatements(string commandText) => CountKeyword(commandText, SelectRegex());

    public static int CountUpdateStatements(string commandText) => CountKeyword(commandText, UpdateRegex());

    public static int CountInsertStatements(string commandText) => CountKeyword(commandText, InsertRegex());

    public static int CountDeleteStatements(string commandText) => CountKeyword(commandText, DeleteRegex());

    private static int CountKeyword(string commandText, Regex regex)
    {
        if (string.IsNullOrWhiteSpace(commandText))
        {
            return 0;
        }

        return regex.Matches(commandText).Count;
    }

    [GeneratedRegex(@"\bSELECT\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SelectRegex();

    [GeneratedRegex(@"\bUPDATE\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UpdateRegex();

    [GeneratedRegex(@"\bINSERT\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InsertRegex();

    [GeneratedRegex(@"\bDELETE\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeleteRegex();
}
