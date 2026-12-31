using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Core.Validation;
using AppointmentUpdate.Infrastructure.Interceptors;
using AppointmentUpdate.Infrastructure.Options;
using AppointmentUpdate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointmentUpdate.Infrastructure.Services;

public sealed class ChunkedSetBasedAppointmentUpdateService
{
    private readonly AppointmentDatabaseOptions _options;
    private readonly SqlCommandMetricsInterceptor _commandInterceptor;

    public ChunkedSetBasedAppointmentUpdateService(
        AppointmentDatabaseOptions options,
        SqlCommandMetricsInterceptor commandInterceptor)
    {
        _options = options;
        _commandInterceptor = commandInterceptor;
    }

    public async Task<(int AffectedRows, int Chunks)> ExpireInChunksAsync(
        ExpireAppointmentsRequest request,
        int chunkSize,
        CancellationToken cancellationToken = default)
    {
        if (chunkSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(chunkSize));
        }

        var clinicId = request.ClinicId;
        var cutoff = ExpireAppointmentsRequestValidator.NormalizeUtc(request.CutoffUtc);
        var updatedAtUtc = ExpireAppointmentsRequestValidator.ResolveUpdatedAtUtc(request);

        await using var db = AppointmentDbContextFactory.Create(_options, _commandInterceptor);
        long lastId = 0;
        var total = 0;
        var chunks = 0;

        while (true)
        {
            var ids = await db.Appointments
                .Where(a =>
                    a.AppointmentId > lastId &&
                    a.ClinicId == clinicId &&
                    a.AppointmentStatus == AppointmentStatus.Pending &&
                    a.AppointmentDate < cutoff &&
                    !a.IsDeleted)
                .OrderBy(a => a.AppointmentId)
                .Select(a => a.AppointmentId)
                .Take(chunkSize)
                .ToListAsync(cancellationToken);

            if (ids.Count == 0)
            {
                break;
            }

            lastId = ids[^1];
            var affected = await db.Appointments
                .Where(a =>
                    ids.Contains(a.AppointmentId) &&
                    a.ClinicId == clinicId &&
                    a.AppointmentStatus == AppointmentStatus.Pending &&
                    a.AppointmentDate < cutoff &&
                    !a.IsDeleted)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(a => a.AppointmentStatus, AppointmentStatus.Expired)
                    .SetProperty(a => a.UpdatedAtUtc, updatedAtUtc),
                    cancellationToken);

            total += affected;
            chunks++;
        }

        return (total, chunks);
    }
}
