using AppointmentUpdate.Core.Models;

namespace AppointmentUpdate.Infrastructure.Diagnostics;

public sealed class MeasurementScope : IDisposable
{
    private static readonly AsyncLocal<MeasurementScope?> CurrentScope = new();

    private readonly MeasurementScope? _previous;
    private readonly List<CapturedCommand> _commands = [];
    private readonly object _gate = new();
    private bool _disposed;

    private MeasurementScope()
    {
        _previous = CurrentScope.Value;
        CurrentScope.Value = this;
    }

    public static MeasurementScope? Current => CurrentScope.Value;

    public static MeasurementScope Begin() => new();

    public IReadOnlyList<CapturedCommand> Commands
    {
        get
        {
            lock (_gate)
            {
                return _commands.ToArray();
            }
        }
    }

    public void Record(CapturedCommand command)
    {
        lock (_gate)
        {
            _commands.Add(command);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        CurrentScope.Value = _previous;
        _disposed = true;
    }
}
