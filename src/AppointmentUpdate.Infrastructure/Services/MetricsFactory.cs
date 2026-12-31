using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Infrastructure.Diagnostics;

namespace AppointmentUpdate.Infrastructure.Services;

internal static class MetricsFactory
{
    public static UpdateExecutionMetrics Create(
        MeasurementScope scope,
        long allocatedBytes,
        long peakWorkingSetBytes)
    {
        var commands = scope.Commands;
        return new UpdateExecutionMetrics
        {
            DbCommandExecutions = commands.Count,
            ReaderExecutions = commands.Count(x => x.ExecutionApi == "Reader"),
            NonQueryExecutions = commands.Count(x => x.ExecutionApi == "NonQuery"),
            ScalarExecutions = commands.Count(x => x.ExecutionApi == "Scalar"),
            FailedCommands = commands.Count(x => x.Failed),
            SelectStatements = commands.Sum(x => SqlStatementClassifier.CountSelectStatements(x.CommandText)),
            UpdateStatements = commands.Sum(x => SqlStatementClassifier.CountUpdateStatements(x.CommandText)),
            InsertStatements = commands.Sum(x => SqlStatementClassifier.CountInsertStatements(x.CommandText)),
            DeleteStatements = commands.Sum(x => SqlStatementClassifier.CountDeleteStatements(x.CommandText)),
            TotalCommandDuration = TimeSpan.FromTicks(commands.Sum(x => x.Duration.Ticks)),
            AllocatedBytes = allocatedBytes,
            PeakWorkingSetBytes = peakWorkingSetBytes,
            Commands = commands
        };
    }
}
