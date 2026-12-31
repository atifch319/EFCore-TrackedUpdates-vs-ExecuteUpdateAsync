using System.Text;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;

namespace AppointmentUpdate.Infrastructure.Services;

public sealed class SqlServerDiagnosticsService
{
    private readonly string _connectionString;

    public SqlServerDiagnosticsService(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<SqlServerEnvironmentInfo> GetEnvironmentAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                @@VERSION AS VersionText,
                CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(128)) AS ProductVersion,
                CAST(SERVERPROPERTY('ProductLevel') AS nvarchar(128)) AS ProductLevel,
                CAST(SERVERPROPERTY('Edition') AS nvarchar(128)) AS Edition,
                CAST(SERVERPROPERTY('EngineEdition') AS int) AS EngineEdition,
                d.compatibility_level AS CompatibilityLevel,
                d.recovery_model_desc AS RecoveryModel,
                d.collation_name AS CollationName
            FROM sys.databases AS d
            WHERE d.name = DB_NAME();
            """;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("Unable to read SQL Server environment information.");
        }

        return new SqlServerEnvironmentInfo(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4),
            reader.GetByte(5),
            reader.GetString(6),
            reader.GetString(7));
    }

    public async Task<string> CaptureActualPlanXmlAsync(string sql, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using (var on = connection.CreateCommand())
        {
            on.CommandText = "SET STATISTICS XML ON;";
            await on.ExecuteNonQueryAsync(cancellationToken);
        }

        string? plan = null;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = sql;
            command.CommandTimeout = 180;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            do
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    if (reader.FieldCount == 1 && reader.GetValue(0) is string xml && xml.Contains("ShowPlanXML", StringComparison.Ordinal))
                    {
                        plan = xml;
                    }
                }
            }
            while (await reader.NextResultAsync(cancellationToken));
        }

        await using (var off = connection.CreateCommand())
        {
            off.CommandText = "SET STATISTICS XML OFF;";
            await off.ExecuteNonQueryAsync(cancellationToken);
        }

        return plan ?? throw new InvalidOperationException("SQL Server did not return an actual execution plan.");
    }

    public static string SummarizePlan(string planXml)
    {
        var document = XDocument.Parse(planXml);
        XNamespace ns = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";
        var operators = document.Descendants(ns + "RelOp")
            .Select(x => $"{x.Attribute("PhysicalOp")?.Value} ({x.Attribute("LogicalOp")?.Value})")
            .Distinct()
            .ToArray();
        var builder = new StringBuilder();
        builder.AppendLine("Operators:");
        foreach (var op in operators)
        {
            builder.AppendLine($"- {op}");
        }

        return builder.ToString();
    }

    public async Task<LogSpaceInfo> GetLogSpaceAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                total_log_size_in_bytes,
                used_log_space_in_bytes,
                used_log_space_in_percent
            FROM sys.dm_db_log_space_usage;
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new LogSpaceInfo(reader.GetInt64(0), reader.GetInt64(1), Convert.ToDouble(reader.GetValue(2)));
    }
}

public sealed record SqlServerEnvironmentInfo(
    string VersionText,
    string ProductVersion,
    string ProductLevel,
    string Edition,
    int EngineEdition,
    byte CompatibilityLevel,
    string RecoveryModel,
    string CollationName);

public sealed record LogSpaceInfo(long TotalLogSizeBytes, long UsedLogSpaceBytes, double UsedLogSpacePercent);
