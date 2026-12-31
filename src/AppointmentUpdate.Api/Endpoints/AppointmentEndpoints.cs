using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Core.Validation;
using AppointmentUpdate.Infrastructure.Services;

namespace AppointmentUpdate.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/appointments/expire/tracked", (
            ExpireAppointmentsRequest request,
            TrackedAppointmentUpdateService service,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
            ExecuteAsync(request, service.ExpireOverduePendingAsync, configuration, cancellationToken));

        app.MapPost("/api/appointments/expire/set-based", (
            ExpireAppointmentsRequest request,
            SetBasedAppointmentUpdateService service,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
            ExecuteAsync(request, service.ExpireOverduePendingAsync, configuration, cancellationToken));

        app.MapPost("/api/appointments/expire/raw-sql", (
            ExpireAppointmentsRequest request,
            ParameterizedRawSqlUpdateService service,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
            ExecuteAsync(request, service.ExpireOverduePendingAsync, configuration, cancellationToken));

        return app;
    }

    private static async Task<IResult> ExecuteAsync(
        ExpireAppointmentsRequest request,
        Func<ExpireAppointmentsRequest, CancellationToken, Task<ExpireAppointmentsResult>> execute,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var errors = ExpireAppointmentsRequestValidator.Validate(request).ToList();
        var allowedClinicId = configuration.GetValue("Demo:TrustedClinicId", 10);
        if (request.ClinicId != allowedClinicId)
        {
            errors.Add($"ClinicId must match the trusted demo clinic context ({allowedClinicId}).");
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors
                .Select((error, index) => new KeyValuePair<string, string[]>($"error{index}", [error]))
                .ToDictionary());
        }

        var result = await execute(request, cancellationToken);
        return Results.Ok(new
        {
            result.StrategyName,
            result.AffectedRows,
            DurationMs = result.Elapsed.TotalMilliseconds,
            result.MaterializedEntities,
            result.TrackedEntities,
            CommandMetrics = new
            {
                result.Metrics.DbCommandExecutions,
                result.Metrics.SelectStatements,
                result.Metrics.UpdateStatements,
                result.Metrics.ReaderExecutions,
                result.Metrics.NonQueryExecutions,
                result.Metrics.AllocatedBytes
            }
        });
    }
}
