using AppointmentUpdate.Core.Enums;
using Microsoft.Data.SqlClient;

namespace AppointmentUpdate.Infrastructure.Services;

public sealed class ResultEquivalenceVerifier
{
    private readonly string _connectionString;

    public ResultEquivalenceVerifier(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<EquivalenceSnapshot> CaptureAsync(
        int clinicId,
        DateTime cutoffUtc,
        DateTime updatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var updatedIds = await QueryIdsAsync(connection, """
            SELECT AppointmentId
            FROM Scheduling.Appointments
            WHERE ClinicId = @ClinicId
              AND AppointmentStatus = @Expired
              AND UpdatedAtUtc = @UpdatedAtUtc
              AND AppointmentDate < @CutoffUtc
              AND IsDeleted = 0
            ORDER BY AppointmentId;
            """, clinicId, cutoffUtc, updatedAtUtc, cancellationToken);

        var remainingEligible = await ScalarAsync(connection, """
            SELECT COUNT(*)
            FROM Scheduling.Appointments
            WHERE ClinicId = @ClinicId
              AND AppointmentStatus = 1
              AND AppointmentDate < @CutoffUtc
              AND IsDeleted = 0;
            """, clinicId, cutoffUtc, updatedAtUtc, cancellationToken);

        var otherClinicChanged = await ScalarAsync(connection, """
            SELECT COUNT(*)
            FROM Scheduling.Appointments
            WHERE ClinicId <> @ClinicId
              AND AppointmentStatus = @Expired
              AND UpdatedAtUtc = @UpdatedAtUtc;
            """, clinicId, cutoffUtc, updatedAtUtc, cancellationToken);

        var deletedChanged = await ScalarAsync(connection, """
            SELECT COUNT(*)
            FROM Scheduling.Appointments
            WHERE IsDeleted = 1
              AND AppointmentStatus = @Expired
              AND UpdatedAtUtc = @UpdatedAtUtc;
            """, clinicId, cutoffUtc, updatedAtUtc, cancellationToken);

        var completedChanged = await ScalarAsync(connection, """
            SELECT COUNT(*)
            FROM Scheduling.Appointments
            WHERE AppointmentStatus = 3
              AND UpdatedAtUtc = @UpdatedAtUtc;
            """, clinicId, cutoffUtc, updatedAtUtc, cancellationToken);

        return new EquivalenceSnapshot(
            updatedIds,
            remainingEligible,
            otherClinicChanged,
            deletedChanged,
            completedChanged);
    }

    public static EquivalenceComparison Compare(EquivalenceSnapshot left, EquivalenceSnapshot right)
    {
        var sameIds = left.UpdatedIds.SequenceEqual(right.UpdatedIds);
        return new EquivalenceComparison(
            sameIds,
            left.UpdatedIds.Count == right.UpdatedIds.Count,
            left.RemainingEligible == 0 && right.RemainingEligible == 0,
            left.OtherClinicChanged == 0 && right.OtherClinicChanged == 0,
            left.DeletedChanged == 0 && right.DeletedChanged == 0,
            left.CompletedChanged == 0 && right.CompletedChanged == 0);
    }

    private static async Task<List<long>> QueryIdsAsync(
        SqlConnection connection,
        string sql,
        int clinicId,
        DateTime cutoffUtc,
        DateTime updatedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        AddParameters(command, clinicId, cutoffUtc, updatedAtUtc);
        var ids = new List<long>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            ids.Add(reader.GetInt64(0));
        }

        return ids;
    }

    private static async Task<int> ScalarAsync(
        SqlConnection connection,
        string sql,
        int clinicId,
        DateTime cutoffUtc,
        DateTime updatedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        AddParameters(command, clinicId, cutoffUtc, updatedAtUtc);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    private static void AddParameters(SqlCommand command, int clinicId, DateTime cutoffUtc, DateTime updatedAtUtc)
    {
        command.Parameters.AddWithValue("@ClinicId", clinicId);
        command.Parameters.AddWithValue("@CutoffUtc", cutoffUtc);
        command.Parameters.AddWithValue("@UpdatedAtUtc", updatedAtUtc);
        command.Parameters.AddWithValue("@Expired", (int)AppointmentStatus.Expired);
    }
}

public sealed record EquivalenceSnapshot(
    IReadOnlyList<long> UpdatedIds,
    int RemainingEligible,
    int OtherClinicChanged,
    int DeletedChanged,
    int CompletedChanged);

public sealed record EquivalenceComparison(
    bool SameUpdatedIds,
    bool SameUpdatedCount,
    bool NoRemainingEligible,
    bool OtherClinicsUnchanged,
    bool SoftDeletedUnchanged,
    bool CompletedUnchanged)
{
    public bool Passed =>
        SameUpdatedIds &&
        SameUpdatedCount &&
        NoRemainingEligible &&
        OtherClinicsUnchanged &&
        SoftDeletedUnchanged &&
        CompletedUnchanged;
}
