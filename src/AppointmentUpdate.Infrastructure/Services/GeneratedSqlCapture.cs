using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Infrastructure.Diagnostics;
using AppointmentUpdate.Infrastructure.Interceptors;
using AppointmentUpdate.Infrastructure.Options;
using AppointmentUpdate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointmentUpdate.Infrastructure.Services;

public static class GeneratedSqlCapture
{
    public static string CaptureTrackedSelectSql(
        AppointmentDatabaseOptions options,
        SqlCommandMetricsInterceptor interceptor,
        int clinicId,
        DateTime cutoffUtc)
    {
        using var db = AppointmentDbContextFactory.Create(options, interceptor);
        return db.Appointments
            .Where(a =>
                a.ClinicId == clinicId &&
                a.AppointmentStatus == AppointmentStatus.Pending &&
                a.AppointmentDate < cutoffUtc &&
                !a.IsDeleted)
            .ToQueryString();
    }

    public static async Task<IReadOnlyList<CapturedCommand>> CaptureExecuteUpdateCommandsAsync(
        SetBasedAppointmentUpdateService service,
        ExpireAppointmentsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await service.ExpireOverduePendingAsync(request, cancellationToken);
        return result.Metrics.Commands;
    }
}
