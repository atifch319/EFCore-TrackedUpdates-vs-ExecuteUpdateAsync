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

public sealed class TrackedAppointmentUpdateService : IAppointmentUpdateService
{
    private readonly AppointmentDatabaseOptions _options;
    private readonly SqlCommandMetricsInterceptor _commandInterceptor;
    private readonly AuditSaveChangesInterceptor? _auditInterceptor;

    public TrackedAppointmentUpdateService(
        AppointmentDatabaseOptions options,
        SqlCommandMetricsInterceptor commandInterceptor,
        AuditSaveChangesInterceptor? auditInterceptor = null)
    {
        _options = options;
        _commandInterceptor = commandInterceptor;
        _auditInterceptor = auditInterceptor;
    }

    public UpdateStrategy Strategy => UpdateStrategy.Tracked;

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

        await using var db = AppointmentDbContextFactory.Create(_options, _commandInterceptor, _auditInterceptor);
        using var scope = MeasurementScope.Begin();
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var workingSetBefore = process.WorkingSet64;
        var stopwatch = Stopwatch.StartNew();

        var appointments = await db.Appointments
            .Where(a =>
                a.ClinicId == clinicId &&
                a.AppointmentStatus == AppointmentStatus.Pending &&
                a.AppointmentDate < cutoff &&
                !a.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var appointment in appointments)
        {
            appointment.AppointmentStatus = AppointmentStatus.Expired;
            appointment.UpdatedAtUtc = updatedAtUtc;
        }

        var saveChangesReturnValue = await db.SaveChangesAsync(cancellationToken);
        stopwatch.Stop();

        process.Refresh();
        var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
        var peakWorkingSet = Math.Max(workingSetBefore, process.WorkingSet64);
        var tracked = db.ChangeTracker.Entries().Count();

        return new ExpireAppointmentsResult
        {
            Strategy = Strategy,
            StrategyName = "TrackedEntityUpdates",
            AffectedRows = appointments.Count,
            SaveChangesReturnValue = saveChangesReturnValue,
            MaterializedEntities = appointments.Count,
            TrackedEntities = tracked,
            Elapsed = stopwatch.Elapsed,
            Metrics = MetricsFactory.Create(scope, allocatedAfter - allocatedBefore, peakWorkingSet)
        };
    }
}
