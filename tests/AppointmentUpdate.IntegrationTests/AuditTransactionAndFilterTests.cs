using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Infrastructure.Persistence;
using AppointmentUpdate.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AppointmentUpdate.IntegrationTests;

[Collection("sqlserver")]
public sealed class AuditTransactionAndFilterTests
{
    private readonly SqlServerFixture _fixture;
    private readonly DateTime _cutoff = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    public AuditTransactionAndFilterTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveChanges_interceptor_sets_audit_timestamp_when_tracked_code_omits_it()
    {
        await _fixture.ResetAsync();
        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor, _fixture.AuditInterceptor);
        var appointment = await db.Appointments.OrderBy(x => x.AppointmentId)
            .FirstAsync(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending);
        appointment.AppointmentStatus = AppointmentStatus.Expired;
        await db.SaveChangesAsync();
        Assert.NotNull(appointment.UpdatedAtUtc);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task ExecuteUpdate_does_not_invoke_savechanges_interceptor()
    {
        await _fixture.ResetAsync();
        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor, _fixture.AuditInterceptor);
        var appointment = await db.Appointments.AsNoTracking().OrderBy(x => x.AppointmentId)
            .FirstAsync(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending);

        await db.Appointments
            .Where(x => x.AppointmentId == appointment.AppointmentId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AppointmentStatus, AppointmentStatus.Expired));

        var reloaded = await db.Appointments.AsNoTracking().SingleAsync(x => x.AppointmentId == appointment.AppointmentId);
        Assert.Equal(AppointmentStatus.Expired, reloaded.AppointmentStatus);
        Assert.Equal(appointment.UpdatedAtUtc, reloaded.UpdatedAtUtc);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Explicit_audit_assignment_is_required_for_set_based_updates()
    {
        await _fixture.ResetAsync();
        var updatedAt = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var service = new SetBasedAppointmentUpdateService(_fixture.Options, _fixture.CommandInterceptor);
        await service.ExpireOverduePendingAsync(new ExpireAppointmentsRequest
        {
            ClinicId = 10,
            CutoffUtc = _cutoff,
            UpdatedAtUtc = updatedAt
        });

        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var expired = await db.Appointments.Where(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Expired).ToListAsync();
        Assert.All(expired, x => Assert.Equal(updatedAt, x.UpdatedAtUtc));
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Two_execute_updates_are_not_atomic_without_an_explicit_transaction()
    {
        await _fixture.ResetAsync();
        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var ids = await db.Appointments.Where(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending)
            .OrderBy(x => x.AppointmentId)
            .Select(x => x.AppointmentId)
            .Take(2)
            .ToListAsync();

        await db.Appointments.Where(x => x.AppointmentId == ids[0])
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AppointmentStatus, AppointmentStatus.Expired));

        try
        {
            await db.Database.ExecuteSqlRawAsync("THROW 50010, 'forced failure', 1;");
        }
        catch (Exception)
        {
            // Second operation failed after the first ExecuteUpdate already committed.
        }

        var first = await db.Appointments.AsNoTracking().SingleAsync(x => x.AppointmentId == ids[0]);
        Assert.Equal(AppointmentStatus.Expired, first.AppointmentStatus);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Explicit_transaction_rolls_back_multiple_execute_updates()
    {
        await _fixture.ResetAsync();
        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var ids = await db.Appointments.Where(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending)
            .OrderBy(x => x.AppointmentId)
            .Select(x => x.AppointmentId)
            .Take(2)
            .ToListAsync();

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Appointments.Where(x => x.AppointmentId == ids[0])
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AppointmentStatus, AppointmentStatus.Expired));
        await db.Appointments.Where(x => x.AppointmentId == ids[1])
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AppointmentStatus, AppointmentStatus.Expired));
        await transaction.RollbackAsync();

        var statuses = await db.Appointments.AsNoTracking()
            .Where(x => ids.Contains(x.AppointmentId))
            .Select(x => x.AppointmentStatus)
            .ToListAsync();
        Assert.All(statuses, status => Assert.Equal(AppointmentStatus.Pending, status));
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task SaveChanges_rolls_back_when_concurrency_fails()
    {
        await _fixture.ResetAsync();
        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var appointments = await db.Appointments
            .Where(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending)
            .OrderBy(x => x.AppointmentId)
            .Take(2)
            .ToListAsync();

        await using var other = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var competing = await other.Appointments.SingleAsync(x => x.AppointmentId == appointments[1].AppointmentId);
        competing.Notes = "conflict";
        await other.SaveChangesAsync();

        foreach (var appointment in appointments)
        {
            appointment.AppointmentStatus = AppointmentStatus.Expired;
        }

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());

        await using var verify = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var first = await verify.Appointments.SingleAsync(x => x.AppointmentId == appointments[0].AppointmentId);
        Assert.Equal(AppointmentStatus.Pending, first.AppointmentStatus);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Global_soft_delete_filter_is_present_in_execute_update_sql()
    {
        await _fixture.ResetAsync();
        var service = new SetBasedAppointmentUpdateService(_fixture.Options, _fixture.CommandInterceptor);
        var result = await service.ExpireOverduePendingAsync(new ExpireAppointmentsRequest
        {
            ClinicId = 10,
            CutoffUtc = _cutoff,
            UpdatedAtUtc = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)
        });

        var sql = string.Join(Environment.NewLine, result.Metrics.Commands.Select(x => x.CommandText));
        Assert.Contains("IsDeleted", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UPDATE", sql, StringComparison.OrdinalIgnoreCase);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Invalid_request_is_rejected()
    {
        var service = new SetBasedAppointmentUpdateService(_fixture.Options, _fixture.CommandInterceptor);
        await Assert.ThrowsAsync<ArgumentException>(() => service.ExpireOverduePendingAsync(new ExpireAppointmentsRequest
        {
            ClinicId = 0,
            CutoffUtc = _cutoff
        }));
    }

    [Fact]
    public async Task Command_counting_excludes_work_outside_measurement_scope()
    {
        await _fixture.ResetAsync();
        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        _ = await db.Appointments.CountAsync();

        var service = new SetBasedAppointmentUpdateService(_fixture.Options, _fixture.CommandInterceptor);
        var result = await service.ExpireOverduePendingAsync(new ExpireAppointmentsRequest
        {
            ClinicId = 10,
            CutoffUtc = _cutoff,
            UpdatedAtUtc = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)
        });

        Assert.Equal(1, result.Metrics.DbCommandExecutions);
        await _fixture.ResetAsync();
    }
}
