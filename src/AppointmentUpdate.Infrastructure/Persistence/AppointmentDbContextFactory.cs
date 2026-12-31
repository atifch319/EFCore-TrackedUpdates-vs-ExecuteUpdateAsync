using AppointmentUpdate.Infrastructure.Interceptors;
using AppointmentUpdate.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AppointmentUpdate.Infrastructure.Persistence;

public static class AppointmentDbContextFactory
{
    public static DbContextOptions<AppointmentDbContext> CreateOptions(
        AppointmentDatabaseOptions options,
        SqlCommandMetricsInterceptor commandInterceptor,
        AuditSaveChangesInterceptor? auditInterceptor = null,
        ILoggerFactory? loggerFactory = null)
    {
        var builder = new DbContextOptionsBuilder<AppointmentDbContext>();
        builder.UseSqlServer(options.ConnectionString, sql =>
        {
            sql.CommandTimeout(options.CommandTimeoutSeconds);
            if (options.MaxBatchSize is int maxBatchSize)
            {
                sql.MaxBatchSize(maxBatchSize);
            }

            if (options.MinBatchSize is int minBatchSize)
            {
                sql.MinBatchSize(minBatchSize);
            }

            if (options.EnableRetryOnFailure)
            {
                sql.EnableRetryOnFailure();
            }
        });

        builder.AddInterceptors(commandInterceptor);
        if (auditInterceptor is not null)
        {
            builder.AddInterceptors(auditInterceptor);
        }

        if (loggerFactory is not null)
        {
            builder.UseLoggerFactory(loggerFactory);
            builder.EnableSensitiveDataLogging();
            builder.EnableDetailedErrors();
        }

        return builder.Options;
    }

    public static AppointmentDbContext Create(
        AppointmentDatabaseOptions options,
        SqlCommandMetricsInterceptor commandInterceptor,
        AuditSaveChangesInterceptor? auditInterceptor = null)
    {
        return new AppointmentDbContext(CreateOptions(options, commandInterceptor, auditInterceptor));
    }
}
