namespace AppointmentUpdate.Core.Models;

public sealed class BenchmarkScenario
{
    public required string Name { get; init; }

    public int TotalRows { get; init; }

    public int MatchingRows { get; init; }

    public int ClinicId { get; init; } = 10;

    public DateTime CutoffUtc { get; init; } = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    public DateTime UpdatedAtUtc { get; init; } = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    public int WarmupCount { get; init; } = 3;

    public int MeasuredCount { get; init; } = 10;
}
