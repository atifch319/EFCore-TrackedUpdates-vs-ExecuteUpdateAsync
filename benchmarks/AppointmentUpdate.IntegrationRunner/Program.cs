using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Infrastructure.Interceptors;
using AppointmentUpdate.Infrastructure.Options;
using AppointmentUpdate.Infrastructure.Services;

var connectionString = Environment.GetEnvironmentVariable("APPOINTMENT_SQL_CONNECTION")
    ?? "Server=localhost,14336;Database=EFCoreBulkUpdateDemo;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;Encrypt=True;Application Name=EFCoreBulkUpdateDemo";

var repoRoot = FindRepoRoot();
var artifacts = Path.Combine(repoRoot, "artifacts");
Directory.CreateDirectory(Path.Combine(artifacts, "integration-benchmarks"));
Directory.CreateDirectory(Path.Combine(artifacts, "generated-sql"));
Directory.CreateDirectory(Path.Combine(artifacts, "execution-plans"));
Directory.CreateDirectory(Path.Combine(artifacts, "sql-server-diagnostics"));
Directory.CreateDirectory(Path.Combine(artifacts, "environment"));
Directory.CreateDirectory(Path.Combine(artifacts, "memory-diagnostics"));

var scripts = Path.Combine(repoRoot, "database");
var bootstrapper = new DatabaseBootstrapper(connectionString, scripts);
var interceptor = new SqlCommandMetricsInterceptor();
var audit = new AuditSaveChangesInterceptor();
var options = new AppointmentDatabaseOptions { ConnectionString = connectionString, CommandTimeoutSeconds = 180 };
var tracked = new TrackedAppointmentUpdateService(options, interceptor, audit);
var setBased = new SetBasedAppointmentUpdateService(options, interceptor);
var rawSql = new ParameterizedRawSqlUpdateService(options, interceptor);
var diagnostics = new SqlServerDiagnosticsService(connectionString);
var verifier = new ResultEquivalenceVerifier(connectionString);
var chunked = new ChunkedSetBasedAppointmentUpdateService(options, interceptor);

var cutoff = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
var updatedAt = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
var request = new ExpireAppointmentsRequest { ClinicId = 10, CutoffUtc = cutoff, UpdatedAtUtc = updatedAt };

var mode = args.FirstOrDefault() ?? "full";
Console.WriteLine($"Mode={mode}");
Console.WriteLine($"Connection={connectionString}");

await bootstrapper.EnsureCreatedAsync();
var environment = await diagnostics.GetEnvironmentAsync();
await File.WriteAllTextAsync(
    Path.Combine(artifacts, "environment", "sql-server.json"),
    JsonSerializer.Serialize(environment, new JsonSerializerOptions { WriteIndented = true }));
await CaptureHostEnvironmentAsync(Path.Combine(artifacts, "environment", "host.json"));

if (mode is "seed-only")
{
    var rows = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 10_000;
    var matching = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 1_000;
    await bootstrapper.SeedAsync(rows, matching);
    Console.WriteLine($"Seeded {rows} rows with {matching} matching.");
    return;
}

if (mode is "plans")
{
    await CapturePlansAsync(restoreAfter: true);
    Console.WriteLine("Plan capture completed.");
    return;
}

if (mode is "smoke")
{
    await bootstrapper.SeedAsync(10_000, 100);
    await RunScenarioAsync("smoke-10000-100", 10_000, 100, warmup: 1, measured: 3, includeRaw: true);
    return;
}

if (mode is "verify")
{
    await bootstrapper.SeedAsync(1_000_000, 10_000);
    await CaptureEquivalenceAsync();
    Console.WriteLine("Equivalence verification completed.");
    return;
}

if (mode is "primary" or "full")
{
    await bootstrapper.SeedAsync(1_000_000, 10_000);
    await CaptureGeneratedSqlAsync();
    await CapturePlansAsync(restoreAfter: true);
    await CaptureEquivalenceAsync();
    await CaptureStatisticsIoAsync();

    await RunScenarioAsync("A-1000000-100", 1_000_000, 100, warmup: 3, measured: 10, includeRaw: true, reseedMatching: true);
    await RunScenarioAsync("A-1000000-1000", 1_000_000, 1_000, warmup: 3, measured: 10, includeRaw: true, reseedMatching: true);
    await RunScenarioAsync("A-1000000-10000", 1_000_000, 10_000, warmup: 3, measured: 10, includeRaw: true, reseedMatching: true);
    await RunScenarioAsync("A-1000000-50000", 1_000_000, 50_000, warmup: 3, measured: 10, includeRaw: true, reseedMatching: true);
}

if (mode is "database-size" or "full")
{
    await bootstrapper.SeedAsync(100_000, 10_000);
    await RunScenarioAsync("B-100000-10000", 100_000, 10_000, warmup: 3, measured: 10, includeRaw: false);
    await bootstrapper.SeedAsync(1_000_000, 10_000);
    await RunScenarioAsync("B-1000000-10000", 1_000_000, 10_000, warmup: 3, measured: 10, includeRaw: false);
}

if (mode is "batch-size" or "full")
{
    await bootstrapper.SeedAsync(1_000_000, 1_000);
    foreach (var batch in new int?[] { null, 20, 42, 100 })
    {
        var batchOptions = new AppointmentDatabaseOptions
        {
            ConnectionString = connectionString,
            CommandTimeoutSeconds = 180,
            MaxBatchSize = batch
        };
        var batchTracked = new TrackedAppointmentUpdateService(batchOptions, interceptor, audit);
        await RunCustomAsync(
            $"C-batch-{(batch?.ToString(CultureInfo.InvariantCulture) ?? "default")}-1000",
            batchTracked,
            setBased,
            warmup: 2,
            measured: 5,
            includeSetBased: false);
    }
}

if (mode is "large" or "full")
{
    await bootstrapper.SeedAsync(1_000_000, 50_000);
    await bootstrapper.ResetBenchmarkDataAsync();
    var beforeLog = await diagnostics.GetLogSpaceAsync();
    var sw = Stopwatch.StartNew();
    var large = await setBased.ExpireOverduePendingAsync(request);
    sw.Stop();
    var afterLog = await diagnostics.GetLogSpaceAsync();
    var largePayload = new
    {
        Strategy = "ExecuteUpdateAsync",
        large.AffectedRows,
        ElapsedMs = sw.Elapsed.TotalMilliseconds,
        LogBefore = beforeLog,
        LogAfter = afterLog
    };
    await File.WriteAllTextAsync(
        Path.Combine(artifacts, "sql-server-diagnostics", "large-update-log.json"),
        JsonSerializer.Serialize(largePayload, new JsonSerializerOptions { WriteIndented = true }));

    await bootstrapper.ResetBenchmarkDataAsync();
    sw.Restart();
    var chunkedResult = await chunked.ExpireInChunksAsync(request, 5_000);
    sw.Stop();
    await File.WriteAllTextAsync(
        Path.Combine(artifacts, "sql-server-diagnostics", "chunked-update.json"),
        JsonSerializer.Serialize(new
        {
            chunkedResult.AffectedRows,
            chunkedResult.Chunks,
            ElapsedMs = sw.Elapsed.TotalMilliseconds
        }, new JsonSerializerOptions { WriteIndented = true }));
}

Console.WriteLine("Runner completed.");

async Task RunScenarioAsync(
    string name,
    int totalRows,
    int matchingRows,
    int warmup,
    int measured,
    bool includeRaw,
    bool reseedMatching = false)
{
    if (reseedMatching)
    {
        await bootstrapper.SeedAsync(totalRows, matchingRows);
    }

    await RunCustomAsync(name, tracked, setBased, warmup, measured, includeSetBased: true, includeRaw ? rawSql : null);
}

async Task RunCustomAsync(
    string name,
    TrackedAppointmentUpdateService trackedService,
    SetBasedAppointmentUpdateService setBasedService,
    int warmup,
    int measured,
    bool includeSetBased,
    ParameterizedRawSqlUpdateService? rawService = null)
{
    var rows = new List<MeasurementRow>();
    var strategies = new List<(string Name, Func<Task<ExpireAppointmentsResult>> Execute)>
    {
        ("Tracked", () => trackedService.ExpireOverduePendingAsync(request))
    };
    if (includeSetBased)
    {
        strategies.Add(("ExecuteUpdate", () => setBasedService.ExpireOverduePendingAsync(request)));
    }

    if (rawService is not null)
    {
        strategies.Add(("RawSql", () => rawService.ExpireOverduePendingAsync(request)));
    }

    var random = new Random(20261231);
    for (var i = 0; i < warmup + measured; i++)
    {
        foreach (var strategy in strategies.OrderBy(_ => random.Next()))
        {
            await bootstrapper.ResetBenchmarkDataAsync();
            var matching = await bootstrapper.CountMatchingAsync(10, cutoff);
            if (matching <= 0 && !name.Contains("empty", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Expected matching rows before {name}/{strategy.Name}, found {matching}.");
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var result = await strategy.Execute();
            if (result.AffectedRows != matching)
            {
                throw new InvalidOperationException($"{strategy.Name} affected {result.AffectedRows}, expected {matching}.");
            }

            if (i >= warmup)
            {
                rows.Add(new MeasurementRow(
                    name,
                    strategy.Name,
                    i - warmup + 1,
                    matching,
                    result.AffectedRows,
                    result.Elapsed.TotalMilliseconds,
                    result.Metrics.AllocatedBytes,
                    result.Metrics.PeakWorkingSetBytes,
                    result.MaterializedEntities,
                    result.TrackedEntities,
                    result.Metrics.SelectStatements,
                    result.Metrics.UpdateStatements,
                    result.Metrics.DbCommandExecutions,
                    result.Metrics.ReaderExecutions,
                    result.Metrics.NonQueryExecutions));
            }
        }
    }

    var csv = new StringBuilder();
    csv.AppendLine("Scenario,Strategy,Iteration,MatchingRows,AffectedRows,ElapsedMs,AllocatedBytes,PeakWorkingSetBytes,MaterializedEntities,TrackedEntities,SelectStatements,UpdateStatements,DbCommandExecutions,ReaderExecutions,NonQueryExecutions");
    foreach (var row in rows)
    {
        csv.AppendLine(string.Join(',',
            row.Scenario,
            row.Strategy,
            row.Iteration,
            row.MatchingRows,
            row.AffectedRows,
            row.ElapsedMs.ToString("G17", CultureInfo.InvariantCulture),
            row.AllocatedBytes,
            row.PeakWorkingSetBytes,
            row.MaterializedEntities,
            row.TrackedEntities,
            row.SelectStatements,
            row.UpdateStatements,
            row.DbCommandExecutions,
            row.ReaderExecutions,
            row.NonQueryExecutions));
    }

    var csvPath = Path.Combine(artifacts, "integration-benchmarks", $"{name}.csv");
    await File.WriteAllTextAsync(csvPath, csv.ToString());
    await File.WriteAllTextAsync(
        Path.Combine(artifacts, "integration-benchmarks", $"{name}-summary.json"),
        JsonSerializer.Serialize(Summarize(rows), new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"Wrote {csvPath}");
}

async Task CaptureEquivalenceAsync()
{
    await bootstrapper.ResetBenchmarkDataAsync();
    var trackedResult = await tracked.ExpireOverduePendingAsync(request);
    var trackedSnapshot = await verifier.CaptureAsync(10, cutoff, updatedAt);

    await bootstrapper.ResetBenchmarkDataAsync();
    var setBasedResult = await setBased.ExpireOverduePendingAsync(request);
    var setBasedSnapshot = await verifier.CaptureAsync(10, cutoff, updatedAt);

    var comparison = ResultEquivalenceVerifier.Compare(trackedSnapshot, setBasedSnapshot);
    var payload = new
    {
        TrackedAffectedRows = trackedResult.AffectedRows,
        SetBasedAffectedRows = setBasedResult.AffectedRows,
        TrackedUpdatedIds = trackedSnapshot.UpdatedIds.Count,
        SetBasedUpdatedIds = setBasedSnapshot.UpdatedIds.Count,
        comparison.SameUpdatedIds,
        comparison.SameUpdatedCount,
        comparison.NoRemainingEligible,
        comparison.OtherClinicsUnchanged,
        comparison.SoftDeletedUnchanged,
        comparison.CompletedUnchanged,
        comparison.Passed
    };

    Directory.CreateDirectory(Path.Combine(artifacts, "result-equivalence"));
    var path = Path.Combine(artifacts, "result-equivalence", "primary-1000000-10000.json");
    await File.WriteAllTextAsync(path, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
    if (!comparison.Passed || trackedResult.AffectedRows != setBasedResult.AffectedRows)
    {
        throw new InvalidOperationException("Tracked and set-based updates did not produce identical business data.");
    }

    await bootstrapper.ResetBenchmarkDataAsync();
    Console.WriteLine($"Wrote {path}");
}

async Task CaptureStatisticsIoAsync()
{
    await bootstrapper.SeedAsync(1_000_000, 10_000);
    await bootstrapper.ResetBenchmarkDataAsync();

    var selectIo = await CaptureIoAsync("""
        SELECT AppointmentId, ClinicId, PatientId, ProviderId, AppointmentDate, AppointmentStatus,
               AppointmentTypeId, VisitReason, Notes, CreatedAtUtc, UpdatedAtUtc, RowVersion, IsDeleted
        FROM Scheduling.Appointments
        WHERE ClinicId = 10 AND AppointmentStatus = 1 AND AppointmentDate < '2026-12-01T00:00:00' AND IsDeleted = 0;
        """);

    await bootstrapper.ResetBenchmarkDataAsync();
    var updateIo = await CaptureIoAsync("""
        UPDATE a
        SET a.AppointmentStatus = 5, a.UpdatedAtUtc = '2026-12-15T12:00:00'
        FROM Scheduling.Appointments AS a
        WHERE a.ClinicId = 10 AND a.AppointmentStatus = 1 AND a.AppointmentDate < '2026-12-01T00:00:00' AND a.IsDeleted = 0;
        """);

    var diagnosticsDir = Path.Combine(artifacts, "sql-server-diagnostics");
    await File.WriteAllTextAsync(Path.Combine(diagnosticsDir, "tracked-select-io.txt"), selectIo);
    await File.WriteAllTextAsync(Path.Combine(diagnosticsDir, "set-based-update-io.txt"), updateIo);
    await File.WriteAllTextAsync(Path.Combine(diagnosticsDir, "statistics-io-time.txt"), $"""
        Diagnostic capture on 1,000,000-row table with 10,000 matching rows.
        These STATISTICS IO/TIME values were captured separately from the primary timed benchmark loop.

        Full-row SELECT (representative of tracked materialization query shape):
        {selectIo.Trim()}

        Set-based UPDATE:
        {updateIo.Trim()}

        Limitations:
        - Captured with SQL Server STATISTICS IO/TIME, not inside the EF Core interceptor measurement scope.
        - Cache was warm if physical reads = 0.
        - SELECT projected the appointment columns used by materialization; it is not a substitute for the batched tracked UPDATE commands.
        """);

    await bootstrapper.ResetBenchmarkDataAsync();
    Console.WriteLine("Captured STATISTICS IO/TIME diagnostics.");
}

async Task<string> CaptureIoAsync(string sql)
{
    var messages = new List<string>();
    await using var connection = new Microsoft.Data.SqlClient.SqlConnection(connectionString);
    connection.InfoMessage += (_, e) => messages.Add(e.Message);
    await connection.OpenAsync();
    await using (var on = connection.CreateCommand())
    {
        on.CommandText = "SET STATISTICS IO ON; SET STATISTICS TIME ON;";
        await on.ExecuteNonQueryAsync();
    }

    await using (var command = connection.CreateCommand())
    {
        command.CommandText = sql;
        command.CommandTimeout = 180;
        await using var reader = await command.ExecuteReaderAsync();
        do
        {
            while (await reader.ReadAsync())
            {
            }
        }
        while (await reader.NextResultAsync());
    }

    return string.Join(Environment.NewLine, messages);
}

async Task CaptureGeneratedSqlAsync()
{
    await bootstrapper.ResetBenchmarkDataAsync();
    var trackedSelect = GeneratedSqlCapture.CaptureTrackedSelectSql(options, interceptor, 10, cutoff);
    await File.WriteAllTextAsync(Path.Combine(artifacts, "generated-sql", "tracked-select.sql"), trackedSelect);

    var setBasedResult = await setBased.ExpireOverduePendingAsync(request);
    await File.WriteAllTextAsync(
        Path.Combine(artifacts, "generated-sql", "executeupdate.sql"),
        string.Join(Environment.NewLine + Environment.NewLine, setBasedResult.Metrics.Commands.Select(FormatCommand)));

    await bootstrapper.ResetBenchmarkDataAsync();
    var trackedResult = await tracked.ExpireOverduePendingAsync(request);
    var sample = trackedResult.Metrics.Commands.Take(3).Select(FormatCommand);
    await File.WriteAllTextAsync(
        Path.Combine(artifacts, "generated-sql", "tracked-commands-sample.sql"),
        string.Join(Environment.NewLine + Environment.NewLine, sample));
    await File.WriteAllTextAsync(
        Path.Combine(artifacts, "generated-sql", "tracked-command-counts.json"),
        JsonSerializer.Serialize(new
        {
            trackedResult.Metrics.DbCommandExecutions,
            trackedResult.Metrics.SelectStatements,
            trackedResult.Metrics.UpdateStatements,
            trackedResult.Metrics.ReaderExecutions,
            SampleBatchUpdateCount = trackedResult.Metrics.Commands
                .Where(c => c.CommandText.Contains("UPDATE", StringComparison.OrdinalIgnoreCase))
                .Select(c => AppointmentUpdate.Infrastructure.Diagnostics.SqlStatementClassifier.CountUpdateStatements(c.CommandText))
                .DefaultIfEmpty(0)
                .Max()
        }, new JsonSerializerOptions { WriteIndented = true }));

    await bootstrapper.ResetBenchmarkDataAsync();
    var rawResult = await rawSql.ExpireOverduePendingAsync(request);
    await File.WriteAllTextAsync(
        Path.Combine(artifacts, "generated-sql", "raw-sql.sql"),
        string.Join(Environment.NewLine + Environment.NewLine, rawResult.Metrics.Commands.Select(FormatCommand)));
    await bootstrapper.ResetBenchmarkDataAsync();
}

async Task CapturePlansAsync(bool restoreAfter)
{
    try
    {
        var selectPlan = await diagnostics.CaptureActualPlanXmlAsync("""
            SELECT AppointmentId, ClinicId, PatientId, ProviderId, AppointmentDate, AppointmentStatus,
                   AppointmentTypeId, VisitReason, Notes, CreatedAtUtc, UpdatedAtUtc, RowVersion, IsDeleted
            FROM Scheduling.Appointments
            WHERE ClinicId = 10 AND AppointmentStatus = 1 AND AppointmentDate < '2026-12-01T00:00:00' AND IsDeleted = 0;
            """);
        await File.WriteAllTextAsync(Path.Combine(artifacts, "execution-plans", "tracked-select.plan.xml"), selectPlan);
        await File.WriteAllTextAsync(Path.Combine(artifacts, "execution-plans", "tracked-select.plan-summary.txt"), SqlServerDiagnosticsService.SummarizePlan(selectPlan));

        await bootstrapper.ResetBenchmarkDataAsync();
        var updatePlan = await diagnostics.CaptureActualPlanXmlAsync("""
            UPDATE a
            SET a.AppointmentStatus = 5, a.UpdatedAtUtc = '2026-12-15T12:00:00'
            FROM Scheduling.Appointments AS a
            WHERE a.ClinicId = 10 AND a.AppointmentStatus = 1 AND a.AppointmentDate < '2026-12-01T00:00:00' AND a.IsDeleted = 0;
            """);
        await File.WriteAllTextAsync(Path.Combine(artifacts, "execution-plans", "set-based-update.plan.xml"), updatePlan);
        await File.WriteAllTextAsync(Path.Combine(artifacts, "execution-plans", "set-based-update.plan-summary.txt"), SqlServerDiagnosticsService.SummarizePlan(updatePlan));
    }
    catch (Exception ex)
    {
        await File.WriteAllTextAsync(Path.Combine(artifacts, "execution-plans", "capture-error.txt"), ex.ToString());
    }

    if (restoreAfter)
    {
        await bootstrapper.ResetBenchmarkDataAsync();
    }
}

static string FormatCommand(CapturedCommand command)
{
    var parameters = string.Join(", ", command.Parameters.Select(p => $"{p.Name}={p.Value}"));
    return $"-- Api={command.ExecutionApi}; DurationMs={command.Duration.TotalMilliseconds:F3}{Environment.NewLine}-- Parameters: {parameters}{Environment.NewLine}{command.CommandText}";
}

static object Summarize(IReadOnlyList<MeasurementRow> rows)
{
    return rows.GroupBy(x => x.Strategy).Select(group =>
    {
        var elapsed = group.Select(x => x.ElapsedMs).ToArray();
        var allocated = group.Select(x => (double)x.AllocatedBytes).ToArray();
        return new
        {
            Strategy = group.Key,
            Samples = group.Count(),
            MatchingRows = group.First().MatchingRows,
            AffectedRows = group.First().AffectedRows,
            MedianElapsedMs = PerformanceCalculator.Median(elapsed),
            StdDevElapsedMs = PerformanceCalculator.StdDev(elapsed),
            MedianAllocatedBytes = PerformanceCalculator.Median(allocated),
            MedianSelectStatements = PerformanceCalculator.Median(group.Select(x => (double)x.SelectStatements).ToArray()),
            MedianUpdateStatements = PerformanceCalculator.Median(group.Select(x => (double)x.UpdateStatements).ToArray()),
            MedianDbCommands = PerformanceCalculator.Median(group.Select(x => (double)x.DbCommandExecutions).ToArray()),
            MaterializedEntities = group.First().MaterializedEntities,
            TrackedEntities = group.First().TrackedEntities
        };
    }).ToArray();
}

static async Task CaptureHostEnvironmentAsync(string path)
{
    var payload = new
    {
        MachineName = Environment.MachineName,
        OS = Environment.OSVersion.ToString(),
        ProcessorCount = Environment.ProcessorCount,
        Framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
        OSDescription = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
        ProcessArchitecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString()
    };
    await File.WriteAllTextAsync(path, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
}

static string FindRepoRoot()
{
    var current = new DirectoryInfo(AppContext.BaseDirectory);
    while (current is not null)
    {
        if (File.Exists(Path.Combine(current.FullName, "AppointmentUpdate.slnx")) ||
            Directory.Exists(Path.Combine(current.FullName, "database")))
        {
            return current.FullName;
        }

        current = current.Parent;
    }

    return Directory.GetCurrentDirectory();
}

internal sealed record MeasurementRow(
    string Scenario,
    string Strategy,
    int Iteration,
    int MatchingRows,
    int AffectedRows,
    double ElapsedMs,
    long AllocatedBytes,
    long PeakWorkingSetBytes,
    int MaterializedEntities,
    int TrackedEntities,
    int SelectStatements,
    int UpdateStatements,
    int DbCommandExecutions,
    int ReaderExecutions,
    int NonQueryExecutions);
