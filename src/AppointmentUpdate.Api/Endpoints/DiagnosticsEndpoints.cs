using AppointmentUpdate.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using AppointmentUpdate.Infrastructure.Options;

namespace AppointmentUpdate.Api.Endpoints;

public static class DiagnosticsEndpoints
{
    public static IEndpointRouteBuilder MapDiagnosticsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/diagnostics/metrics", async (
            AppointmentDatabaseOptions options,
            DatabaseBootstrapper bootstrapper,
            CancellationToken cancellationToken) =>
        {
            var matching = await bootstrapper.CountMatchingAsync(
                10,
                new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                cancellationToken);

            await using var connection = new SqlConnection(options.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Scheduling.Appointments;";
            var total = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));

            return Results.Ok(new
            {
                Database = connection.Database,
                TotalRows = total,
                MatchingPendingRows = matching,
                ProcessWorkingSetBytes = Environment.WorkingSet
            });
        });

        return app;
    }
}
