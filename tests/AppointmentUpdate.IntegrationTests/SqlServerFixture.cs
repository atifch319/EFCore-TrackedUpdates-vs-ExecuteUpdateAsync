using AppointmentUpdate.Infrastructure.Interceptors;
using AppointmentUpdate.Infrastructure.Options;
using AppointmentUpdate.Infrastructure.Services;
using Testcontainers.MsSql;

namespace AppointmentUpdate.IntegrationTests;

public sealed class SqlServerFixture : IAsyncLifetime
{
    private MsSqlContainer? _container;

    public string ConnectionString { get; private set; } = string.Empty;

    public AppointmentDatabaseOptions Options { get; private set; } = new();

    public SqlCommandMetricsInterceptor CommandInterceptor { get; } = new();

    public AuditSaveChangesInterceptor AuditInterceptor { get; } = new();

    public DatabaseBootstrapper Bootstrapper { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable("APPOINTMENT_SQL_CONNECTION");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            ConnectionString = configured.Replace("EFCoreBulkUpdateDemo", "EFCoreBulkUpdateDemo_Tests", StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            try
            {
                _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest")
                    .WithPassword("Your_strong_Password123")
                    .Build();
                await _container.StartAsync();
                ConnectionString = _container.GetConnectionString().Replace("master", "EFCoreBulkUpdateDemo_Tests", StringComparison.OrdinalIgnoreCase);
                if (!ConnectionString.Contains("Database=", StringComparison.OrdinalIgnoreCase) &&
                    !ConnectionString.Contains("Initial Catalog=", StringComparison.OrdinalIgnoreCase))
                {
                    ConnectionString += ";Database=EFCoreBulkUpdateDemo_Tests";
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "SQL Server is required for integration tests. Start docker compose or set APPOINTMENT_SQL_CONNECTION.",
                    ex);
            }
        }

        Options = new AppointmentDatabaseOptions
        {
            ConnectionString = ConnectionString,
            CommandTimeoutSeconds = 120
        };

        Bootstrapper = new DatabaseBootstrapper(ConnectionString, ResolveScriptsDirectory());
        await Bootstrapper.EnsureCreatedAsync();
        await Bootstrapper.SeedAsync(totalRows: 400, matchingRows: 25);
    }

    public async Task ResetAsync()
    {
        await Bootstrapper.ResetBenchmarkDataAsync();
    }

    public ValueTask DisposeAsync()
    {
        return _container?.DisposeAsync() ?? ValueTask.CompletedTask;
    }

    public static string ResolveScriptsDirectory()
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

[CollectionDefinition("sqlserver")]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>;
