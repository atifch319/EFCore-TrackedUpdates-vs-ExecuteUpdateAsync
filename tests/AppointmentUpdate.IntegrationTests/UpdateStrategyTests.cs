using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Infrastructure.Persistence;
using AppointmentUpdate.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AppointmentUpdate.IntegrationTests;

[Collection("sqlserver")]
public sealed class UpdateStrategyTests
{
    private readonly SqlServerFixture _fixture;
    private readonly DateTime _cutoff = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private readonly DateTime _updatedAt = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    public UpdateStrategyTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Empty_matching_dataset_updates_zero_rows()
    {
        await _fixture.Bootstrapper.SeedAsync(50, 0);
        var result = await CreateSetBased().ExpireOverduePendingAsync(Request());
        Assert.Equal(0, result.AffectedRows);
        await _fixture.Bootstrapper.SeedAsync(400, 25);
    }

    [Fact]
    public async Task Single_matching_appointment_is_expired()
    {
        await _fixture.Bootstrapper.SeedAsync(40, 1);
        var result = await CreateTracked().ExpireOverduePendingAsync(Request());
        Assert.Equal(1, result.AffectedRows);
        await _fixture.Bootstrapper.SeedAsync(400, 25);
    }

    [Fact]
    public async Task Tracked_and_set_based_updates_produce_identical_business_outcomes()
    {
        await _fixture.ResetAsync();
        var tracked = await CreateTracked().ExpireOverduePendingAsync(Request());
        var trackedSnapshot = await Verifier().CaptureAsync(10, _cutoff, _updatedAt);

        await _fixture.ResetAsync();
        var setBased = await CreateSetBased().ExpireOverduePendingAsync(Request());
        var setBasedSnapshot = await Verifier().CaptureAsync(10, _cutoff, _updatedAt);

        Assert.Equal(25, tracked.AffectedRows);
        Assert.Equal(tracked.AffectedRows, setBased.AffectedRows);
        var comparison = ResultEquivalenceVerifier.Compare(trackedSnapshot, setBasedSnapshot);
        Assert.True(comparison.Passed);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Only_eligible_pending_rows_are_updated()
    {
        await _fixture.ResetAsync();
        await CreateSetBased().ExpireOverduePendingAsync(Request());
        var snapshot = await Verifier().CaptureAsync(10, _cutoff, _updatedAt);
        Assert.Equal(25, snapshot.UpdatedIds.Count);
        Assert.Equal(0, snapshot.RemainingEligible);
        Assert.Equal(0, snapshot.OtherClinicChanged);
        Assert.Equal(0, snapshot.DeletedChanged);
        Assert.Equal(0, snapshot.CompletedChanged);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task ExecuteUpdate_returns_affected_row_count_and_does_not_track_entities()
    {
        await _fixture.ResetAsync();
        var result = await CreateSetBased().ExpireOverduePendingAsync(Request());
        Assert.Equal(25, result.AffectedRows);
        Assert.Equal(0, result.MaterializedEntities);
        Assert.Equal(0, result.TrackedEntities);
        Assert.Contains(result.Metrics.Commands, c => c.CommandText.Contains("UPDATE", StringComparison.OrdinalIgnoreCase));
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Tracked_update_materializes_and_tracks_matching_entities()
    {
        await _fixture.ResetAsync();
        var result = await CreateTracked().ExpireOverduePendingAsync(Request());
        Assert.Equal(25, result.MaterializedEntities);
        Assert.Equal(25, result.TrackedEntities);
        Assert.True(result.Metrics.SelectStatements >= 1);
        Assert.True(result.Metrics.UpdateStatements >= 1);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Cancellation_is_propagated()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            CreateSetBased().ExpireOverduePendingAsync(Request(), cts.Token));
    }

    [Fact]
    public async Task Repeated_expiration_is_idempotent()
    {
        await _fixture.ResetAsync();
        var first = await CreateSetBased().ExpireOverduePendingAsync(Request());
        var second = await CreateSetBased().ExpireOverduePendingAsync(Request());
        Assert.Equal(25, first.AffectedRows);
        Assert.Equal(0, second.AffectedRows);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Unrelated_columns_are_preserved()
    {
        await _fixture.ResetAsync();
        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        var before = await ReadFingerprintAsync(connection);
        await CreateSetBased().ExpireOverduePendingAsync(Request());
        var after = await ReadFingerprintAsync(connection);
        Assert.Equal(before, after);
        await _fixture.ResetAsync();
    }

    [Fact]
    public async Task Raw_sql_matches_execute_update_affected_rows()
    {
        await _fixture.ResetAsync();
        var raw = await new ParameterizedRawSqlUpdateService(_fixture.Options, _fixture.CommandInterceptor)
            .ExpireOverduePendingAsync(Request());
        Assert.Equal(25, raw.AffectedRows);
        await _fixture.ResetAsync();
    }

    private ExpireAppointmentsRequest Request() => new()
    {
        ClinicId = 10,
        CutoffUtc = _cutoff,
        UpdatedAtUtc = _updatedAt
    };

    private TrackedAppointmentUpdateService CreateTracked() =>
        new(_fixture.Options, _fixture.CommandInterceptor, _fixture.AuditInterceptor);

    private SetBasedAppointmentUpdateService CreateSetBased() =>
        new(_fixture.Options, _fixture.CommandInterceptor);

    private ResultEquivalenceVerifier Verifier() => new(_fixture.ConnectionString);

    private static async Task<string> ReadFingerprintAsync(SqlConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', CONCAT(
                COUNT(*), '|',
                SUM(CONVERT(bigint, ClinicId)), '|',
                SUM(PatientId), '|',
                SUM(CONVERT(bigint, ProviderId)), '|',
                SUM(CONVERT(bigint, AppointmentTypeId)), '|',
                SUM(CONVERT(int, IsDeleted))
            )), 2)
            FROM Scheduling.Appointments;
            """;
        return (string)(await command.ExecuteScalarAsync() ?? string.Empty);
    }
}
