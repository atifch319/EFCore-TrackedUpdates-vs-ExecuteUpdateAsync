using Microsoft.Data.SqlClient;

namespace AppointmentUpdate.Infrastructure.Services;

public static class SqlScriptExecutor
{
    public static async Task ExecuteFileAsync(
        string connectionString,
        string path,
        CancellationToken cancellationToken = default)
    {
        var sql = await File.ReadAllTextAsync(path, cancellationToken);
        await ExecuteBatchesAsync(connectionString, sql, cancellationToken);
    }

    public static async Task ExecuteBatchesAsync(
        string connectionString,
        string sql,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var batch in SplitBatches(sql))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = batch;
            command.CommandTimeout = 0;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    public static IEnumerable<string> SplitBatches(string sql)
    {
        using var reader = new StringReader(sql);
        var current = new System.Text.StringBuilder();
        while (reader.ReadLine() is { } line)
        {
            if (line.Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
            {
                var batch = current.ToString().Trim();
                if (batch.Length > 0)
                {
                    yield return batch;
                }

                current.Clear();
                continue;
            }

            current.AppendLine(line);
        }

        var last = current.ToString().Trim();
        if (last.Length > 0)
        {
            yield return last;
        }
    }
}
