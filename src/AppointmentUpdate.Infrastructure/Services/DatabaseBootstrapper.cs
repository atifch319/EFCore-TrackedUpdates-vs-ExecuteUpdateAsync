using Microsoft.Data.SqlClient;

namespace AppointmentUpdate.Infrastructure.Services;

public sealed class DatabaseBootstrapper
{
    private readonly string _connectionString;
    private readonly string _scriptsDirectory;

    public DatabaseBootstrapper(string connectionString, string scriptsDirectory)
    {
        _connectionString = connectionString;
        _scriptsDirectory = scriptsDirectory;
    }

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        var builder = new SqlConnectionStringBuilder(_connectionString);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("Connection string must include a database name.");
        }

        var master = new SqlConnectionStringBuilder(_connectionString)
        {
            InitialCatalog = "master"
        }.ConnectionString;

        await using (var connection = new SqlConnection(master))
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = $"""
                IF DB_ID(@DatabaseName) IS NULL
                BEGIN
                    DECLARE @sql nvarchar(max) = N'CREATE DATABASE [' + REPLACE(@DatabaseName, ']', ']]') + N'];';
                    EXEC (@sql);
                END
                """;
            command.Parameters.AddWithValue("@DatabaseName", databaseName);
            await command.ExecuteNonQueryAsync(cancellationToken);

            command.Parameters.Clear();
            command.CommandText = $"""
                ALTER DATABASE [{databaseName.Replace("]", "]]")}] SET RECOVERY SIMPLE;
                ALTER DATABASE [{databaseName.Replace("]", "]]")}] SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;
                """;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        var schemaSql = await File.ReadAllTextAsync(Path.Combine(_scriptsDirectory, "02-create-schema.sql"), cancellationToken);
        var indexSql = await File.ReadAllTextAsync(Path.Combine(_scriptsDirectory, "03-create-indexes.sql"), cancellationToken);
        await SqlScriptExecutor.ExecuteBatchesAsync(_connectionString, schemaSql, cancellationToken);
        await SqlScriptExecutor.ExecuteBatchesAsync(_connectionString, indexSql, cancellationToken);
    }

    public async Task SeedAsync(int totalRows, int matchingRows, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandTimeout = 0;
        command.CommandText = "EXEC Scheduling.SeedAppointments @TotalRows, @MatchingRows, @Seed;";
        command.Parameters.AddWithValue("@TotalRows", totalRows);
        command.Parameters.AddWithValue("@MatchingRows", matchingRows);
        command.Parameters.AddWithValue("@Seed", 20261201);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task ResetBenchmarkDataAsync(CancellationToken cancellationToken = default)
    {
        await SqlScriptExecutor.ExecuteFileAsync(
            _connectionString,
            Path.Combine(_scriptsDirectory, "05-reset-benchmark-data.sql"),
            cancellationToken);
    }

    public async Task<int> CountMatchingAsync(int clinicId, DateTime cutoffUtc, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM Scheduling.Appointments
            WHERE ClinicId = @ClinicId
              AND AppointmentStatus = 1
              AND AppointmentDate < @CutoffUtc
              AND IsDeleted = 0;
            """;
        command.Parameters.AddWithValue("@ClinicId", clinicId);
        command.Parameters.AddWithValue("@CutoffUtc", cutoffUtc);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }
}
