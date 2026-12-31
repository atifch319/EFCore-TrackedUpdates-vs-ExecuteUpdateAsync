using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointmentUpdate.IntegrationTests;

[Collection("sqlserver")]
public sealed class ConcurrencyAndConsistencyTests
{
    private readonly SqlServerFixture _fixture;

    public ConcurrencyAndConsistencyTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Tracked_update_detects_rowversion_conflict()
    {
        await _fixture.ResetAsync();
        await using var reader = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var appointment = await reader.Appointments.OrderBy(x => x.AppointmentId).FirstAsync(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending);
        var originalVersion = appointment.RowVersion.ToArray();

        await using var writer = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var competing = await writer.Appointments.SingleAsync(x => x.AppointmentId == appointment.AppointmentId);
        competing.Notes = "concurrent writer";
        await writer.SaveChangesAsync();

        appointment.AppointmentStatus = AppointmentStatus.Expired;
        appointment.UpdatedAtUtc = DateTime.UtcNow;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => reader.SaveChangesAsync());
        Assert.NotEmpty(originalVersion);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task ExecuteUpdate_without_rowversion_predicate_overwrites_competing_change()
    {
        await _fixture.ResetAsync();
        await using var reader = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var appointment = await reader.Appointments.AsNoTracking()
            .OrderBy(x => x.AppointmentId)
            .FirstAsync(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending);

        await using var writer = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var competing = await writer.Appointments.SingleAsync(x => x.AppointmentId == appointment.AppointmentId);
        competing.AppointmentStatus = AppointmentStatus.Confirmed;
        await writer.SaveChangesAsync();

        await using var updater = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var affected = await updater.Appointments
            .Where(x => x.AppointmentId == appointment.AppointmentId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AppointmentStatus, AppointmentStatus.Expired));

        Assert.Equal(1, affected);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task ExecuteUpdate_with_rowversion_predicate_reports_conflict_as_zero_rows()
    {
        await _fixture.ResetAsync();
        await using var reader = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var appointment = await reader.Appointments.AsNoTracking()
            .OrderBy(x => x.AppointmentId)
            .FirstAsync(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending);
        var originalVersion = appointment.RowVersion.ToArray();

        await using var writer = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var competing = await writer.Appointments.SingleAsync(x => x.AppointmentId == appointment.AppointmentId);
        competing.Notes = "changed";
        await writer.SaveChangesAsync();

        await using var updater = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var affected = await updater.Appointments
            .Where(x => x.AppointmentId == appointment.AppointmentId && x.RowVersion == originalVersion)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AppointmentStatus, AppointmentStatus.Expired));

        Assert.Equal(0, affected);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task ExecuteUpdate_does_not_refresh_already_tracked_entities()
    {
        await _fixture.ResetAsync();
        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var appointment = await db.Appointments.OrderBy(x => x.AppointmentId)
            .FirstAsync(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending);

        await db.Appointments
            .Where(x => x.AppointmentId == appointment.AppointmentId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.AppointmentStatus, AppointmentStatus.Expired)
                .SetProperty(x => x.UpdatedAtUtc, new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)));

        Assert.Equal(AppointmentStatus.Pending, appointment.AppointmentStatus);

        appointment.Notes = "stale tracked write";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task ReloadAsync_refreshes_tracked_entity_after_set_based_update()
    {
        await _fixture.ResetAsync();
        await using var db = AppointmentDbContextFactory.Create(_fixture.Options, _fixture.CommandInterceptor);
        var appointment = await db.Appointments.OrderBy(x => x.AppointmentId)
            .FirstAsync(x => x.ClinicId == 10 && x.AppointmentStatus == AppointmentStatus.Pending);

        await db.Appointments
            .Where(x => x.AppointmentId == appointment.AppointmentId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AppointmentStatus, AppointmentStatus.Expired));

        await db.Entry(appointment).ReloadAsync();
        Assert.Equal(AppointmentStatus.Expired, appointment.AppointmentStatus);
        await _fixture.ResetAsync();
    }
}
