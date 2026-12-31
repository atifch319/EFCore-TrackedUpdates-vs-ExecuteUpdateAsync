namespace AppointmentUpdate.Core.Models;

public sealed class UpdateExecutionMetrics
{
    public int DbCommandExecutions { get; init; }

    public int ReaderExecutions { get; init; }

    public int NonQueryExecutions { get; init; }

    public int ScalarExecutions { get; init; }

    public int FailedCommands { get; init; }

    public int SelectStatements { get; init; }

    public int UpdateStatements { get; init; }

    public int InsertStatements { get; init; }

    public int DeleteStatements { get; init; }

    public TimeSpan TotalCommandDuration { get; init; }

    public long AllocatedBytes { get; init; }

    public long PeakWorkingSetBytes { get; init; }

    public IReadOnlyList<CapturedCommand> Commands { get; init; } = [];
}

public sealed class CapturedCommand
{
    public required string ExecutionApi { get; init; }

    public required string CommandText { get; init; }

    public TimeSpan Duration { get; init; }

    public bool Failed { get; init; }

    public IReadOnlyList<CapturedParameter> Parameters { get; init; } = [];
}

public sealed class CapturedParameter
{
    public required string Name { get; init; }

    public string? DbType { get; init; }

    public object? Value { get; init; }

    public int? Size { get; init; }
}
