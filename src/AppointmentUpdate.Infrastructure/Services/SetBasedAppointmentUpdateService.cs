using System.Diagnostics;
using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Core.Interfaces;
using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Core.Validation;
using AppointmentUpdate.Infrastructure.Diagnostics;
using AppointmentUpdate.Infrastructure.Interceptors;
using AppointmentUpdate.Infrastructure.Options;
using AppointmentUpdate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointmentUpdate.Infrastructure.Services;

public sealed class SetBasedAppointmentUpdateService : IAppointmentUpdateService
{
    private readonly AppointmentDatabaseOptions _options;
    private readonly SqlCommandMetricsInterceptor _commandInterceptor;

    public SetBasedAppointmentUpdateService(
        AppointmentDatabaseOptions options,
        SqlCommandMetricsInterceptor commandInterceptor)
    {
        _options = options;
        _commandInterceptor = commandInterceptor;
    }

    public UpdateStrategy Strategy => UpdateStrategy.ExecuteUpdate;

    public async Task<ExpireAppointmentsResult> ExpireOverduePendingAsync(
        ExpireAppointmentsRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = ExpireAppointmentsRequestValidator.Validate(request);
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", errors));
        }

        var clinicId = request.ClinicId;
        var cutoff = ExpireAppointmentsRequestValidator.NormalizeUtc(request.CutoffUtc);
        var updatedAtUtc = ExpireAppointmentsRequestValidator.ResolveUpdatedAtUtc(request);

        await using var db = AppointmentDbContextFactory.Create(_options, _commandInterceptor);
        using var scope = MeasurementScope.Begin();
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var workingSetBefore = process.WorkingSet64;
        var stopwatch = Stopwatch.StartNew();

        var affectedRows = await db.Appointments
            .Where(a =>
                a.ClinicId == clinicId &&
                a.AppointmentStatus == AppointmentStatus.Pending &&
                a.AppointmentDate < cutoff &&
                !a.IsDeleted)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.AppointmentStatus, AppointmentStatus.Expired)
                .SetProperty(a => a.UpdatedAtUtc, updatedAtUtc),
                cancellationToken);

        stopwatch.Stop();
        process.Refresh();
        var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
        var peakWorkingSet = Math.Max(workingSetBefore, process.WorkingSet64);

        return new ExpireAppointmentsResult
        {
            Strategy = Strategy,
            StrategyName = "ExecuteUpdateAsync",
            AffectedRows = affectedRows,
            MaterializedEntities = 0,
            TrackedEntities = db.ChangeTracker.Entries().Count(),
            Elapsed = stopwatch.Elapsed,
            Metrics = MetricsFactory.Create(scope, allocatedAfter - allocatedBefore, peakWorkingSet)
        };
    }
}
