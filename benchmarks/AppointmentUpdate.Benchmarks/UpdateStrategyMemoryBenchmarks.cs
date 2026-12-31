using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Infrastructure.Interceptors;
using AppointmentUpdate.Infrastructure.Options;
using AppointmentUpdate.Infrastructure.Services;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;

namespace AppointmentUpdate.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(RunStrategy.Monitoring, warmupCount: 3, iterationCount: 10)]
public class UpdateStrategyMemoryBenchmarks
{
    private DatabaseBootstrapper _bootstrapper = null!;
    private TrackedAppointmentUpdateService _tracked = null!;
    private SetBasedAppointmentUpdateService _setBased = null!;
    private ParameterizedRawSqlUpdateService _rawSql = null!;
    private ExpireAppointmentsRequest _request = null!;

    [GlobalSetup]
    public void Setup()
    {
        var connectionString = Environment.GetEnvironmentVariable("APPOINTMENT_SQL_CONNECTION")
            ?? "Server=localhost,14336;Database=EFCoreBulkUpdateDemo;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;Encrypt=True";
        var options = new AppointmentDatabaseOptions { ConnectionString = connectionString, CommandTimeoutSeconds = 180 };
        var interceptor = new SqlCommandMetricsInterceptor();
        var scripts = ResolveScriptsDirectory();
        _bootstrapper = new DatabaseBootstrapper(connectionString, scripts);
        _bootstrapper.EnsureCreatedAsync().GetAwaiter().GetResult();
        _bootstrapper.SeedAsync(10_000, 1_000).GetAwaiter().GetResult();
        _tracked = new TrackedAppointmentUpdateService(options, interceptor, new AuditSaveChangesInterceptor());
        _setBased = new SetBasedAppointmentUpdateService(options, interceptor);
        _rawSql = new ParameterizedRawSqlUpdateService(options, interceptor);
        _request = new ExpireAppointmentsRequest
        {
            ClinicId = 10,
            CutoffUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAtUtc = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)
        };
    }

    [IterationSetup]
    public void Restore()
    {
        _bootstrapper.ResetBenchmarkDataAsync().GetAwaiter().GetResult();
    }

    [Benchmark(Baseline = true)]
    public Task<ExpireAppointmentsResult> Tracked() => _tracked.ExpireOverduePendingAsync(_request);

    [Benchmark]
    public Task<ExpireAppointmentsResult> ExecuteUpdate() => _setBased.ExpireOverduePendingAsync(_request);

    [Benchmark]
    public Task<ExpireAppointmentsResult> RawSql() => _rawSql.ExpireOverduePendingAsync(_request);

    private static string ResolveScriptsDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "database");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("database scripts directory was not found.");
    }
}
