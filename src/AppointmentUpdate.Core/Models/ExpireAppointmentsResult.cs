using AppointmentUpdate.Core.Enums;

namespace AppointmentUpdate.Core.Models;

public sealed class ExpireAppointmentsResult
{
    public required UpdateStrategy Strategy { get; init; }

    public required string StrategyName { get; init; }

    public int AffectedRows { get; init; }

    public int? SaveChangesReturnValue { get; init; }

    public int MaterializedEntities { get; init; }

    public int TrackedEntities { get; init; }

    public TimeSpan Elapsed { get; init; }

    public required UpdateExecutionMetrics Metrics { get; init; }
}
