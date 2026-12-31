using AppointmentUpdate.Api.Endpoints;
using AppointmentUpdate.Infrastructure.Interceptors;
using AppointmentUpdate.Infrastructure.Options;
using AppointmentUpdate.Infrastructure.Persistence;
using AppointmentUpdate.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.Configure<AppointmentDatabaseOptions>(
    builder.Configuration.GetSection(AppointmentDatabaseOptions.SectionName));

var databaseOptions = builder.Configuration
    .GetSection(AppointmentDatabaseOptions.SectionName)
    .Get<AppointmentDatabaseOptions>() ?? new AppointmentDatabaseOptions();

var envConnection = Environment.GetEnvironmentVariable("APPOINTMENT_SQL_CONNECTION");
if (!string.IsNullOrWhiteSpace(envConnection))
{
    databaseOptions.ConnectionString = envConnection;
}

builder.Services.AddSingleton(databaseOptions);
builder.Services.AddSingleton<SqlCommandMetricsInterceptor>();
builder.Services.AddSingleton<AuditSaveChangesInterceptor>();
builder.Services.AddSingleton(sp =>
    new TrackedAppointmentUpdateService(
        sp.GetRequiredService<AppointmentDatabaseOptions>(),
        sp.GetRequiredService<SqlCommandMetricsInterceptor>(),
        sp.GetRequiredService<AuditSaveChangesInterceptor>()));
builder.Services.AddSingleton<SetBasedAppointmentUpdateService>();
builder.Services.AddSingleton<ParameterizedRawSqlUpdateService>();
builder.Services.AddSingleton(sp =>
    new DatabaseBootstrapper(
        sp.GetRequiredService<AppointmentDatabaseOptions>().ConnectionString,
        ResolveScriptsDirectory()));
builder.Services.AddDbContext<AppointmentDbContext>(options =>
    options.UseSqlServer(databaseOptions.ConnectionString));

builder.Services.AddHealthChecks()
    .AddCheck("live", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy())
    .AddDbContextCheck<AppointmentDbContext>("sqlserver");

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Demo")
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Name == "live"
});
app.MapHealthChecks("/health/ready");
app.MapAppointmentEndpoints();
app.MapDiagnosticsEndpoints();

if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Demo")
{
    app.MapDemoEndpoints();
}

app.Run();

static string ResolveScriptsDirectory()
{
    var candidates = new[]
    {
        Path.Combine(AppContext.BaseDirectory, "database"),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "database")),
        Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "database")),
        Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "database"))
    };

    return candidates.FirstOrDefault(Directory.Exists)
        ?? throw new DirectoryNotFoundException("Unable to locate the database scripts directory.");
}

public partial class Program;
