using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Core.Validation;
using AppointmentUpdate.Infrastructure.Diagnostics;
using AppointmentUpdate.Infrastructure.Services;

namespace AppointmentUpdate.UnitTests;

public sealed class ValidatorTests
{
    [Fact]
    public void Rejects_missing_request()
    {
        var errors = ExpireAppointmentsRequestValidator.Validate(null);
        Assert.Contains(errors, x => x.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Rejects_non_positive_clinic()
    {
        var errors = ExpireAppointmentsRequestValidator.Validate(new ExpireAppointmentsRequest
        {
            ClinicId = 0,
            CutoffUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        Assert.Contains(errors, x => x.Contains("ClinicId", StringComparison.Ordinal));
    }

    [Fact]
    public void Accepts_valid_utc_request()
    {
        var errors = ExpireAppointmentsRequestValidator.Validate(new ExpireAppointmentsRequest
        {
            ClinicId = 10,
            CutoffUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        Assert.Empty(errors);
    }
}

public sealed class SqlClassifierTests
{
    [Fact]
    public void Counts_batched_update_statements_separately_from_commands()
    {
        const string sql = """
            SET NOCOUNT ON;
            UPDATE [s].[Appointments] SET [AppointmentStatus] = @p0 WHERE [AppointmentId] = @p1;
            SELECT [RowVersion] FROM [Scheduling].[Appointments] WHERE @@ROWCOUNT = 1 AND [AppointmentId] = @p1;
            UPDATE [s].[Appointments] SET [AppointmentStatus] = @p2 WHERE [AppointmentId] = @p3;
            SELECT [RowVersion] FROM [Scheduling].[Appointments] WHERE @@ROWCOUNT = 1 AND [AppointmentId] = @p3;
            """;

        Assert.Equal(2, SqlStatementClassifier.CountUpdateStatements(sql));
        Assert.Equal(2, SqlStatementClassifier.CountSelectStatements(sql));
    }
}

public sealed class PerformanceCalculatorTests
{
    [Fact]
    public void Calculates_speed_ratio_and_reductions()
    {
        Assert.Equal(4d, PerformanceCalculator.SpeedRatio(20, 5));
        Assert.Equal(75d, PerformanceCalculator.PercentReduction(20, 5));
        Assert.Null(PerformanceCalculator.SpeedRatio(20, 0));
        Assert.Null(PerformanceCalculator.PercentReduction(0, 5));
    }

    [Fact]
    public void Computes_median()
    {
        Assert.Equal(3d, PerformanceCalculator.Median([1, 3, 9]));
        Assert.Equal(4d, PerformanceCalculator.Median([1, 3, 5, 9]));
    }
}
