using System.Collections.Concurrent;
using System.Data.Common;
using AppointmentUpdate.Core.Models;
using AppointmentUpdate.Infrastructure.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AppointmentUpdate.Infrastructure.Interceptors;

public sealed class SqlCommandMetricsInterceptor : DbCommandInterceptor
{
    private readonly ConcurrentDictionary<Guid, byte> _completed = new();

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        Record(command, eventData, "Reader", failed: false);
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        Record(command, eventData, "Reader", failed: false);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override int NonQueryExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result)
    {
        Record(command, eventData, "NonQuery", failed: false);
        return base.NonQueryExecuted(command, eventData, result);
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        Record(command, eventData, "NonQuery", failed: false);
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override object? ScalarExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result)
    {
        Record(command, eventData, "Scalar", failed: false);
        return base.ScalarExecuted(command, eventData, result);
    }

    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result,
        CancellationToken cancellationToken = default)
    {
        Record(command, eventData, "Scalar", failed: false);
        return base.ScalarExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData)
    {
        Record(command, eventData, eventData.ExecuteMethod.ToString(), failed: true);
        base.CommandFailed(command, eventData);
    }

    public override Task CommandFailedAsync(
        DbCommand command,
        CommandErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Record(command, eventData, eventData.ExecuteMethod.ToString(), failed: true);
        return base.CommandFailedAsync(command, eventData, cancellationToken);
    }

    private void Record(DbCommand command, CommandEndEventData eventData, string api, bool failed)
    {
        var scope = MeasurementScope.Current;
        if (scope is null)
        {
            return;
        }

        if (!_completed.TryAdd(eventData.CommandId, 0))
        {
            return;
        }

        if (_completed.Count > 50_000)
        {
            _completed.Clear();
        }

        var parameters = new List<CapturedParameter>(command.Parameters.Count);
        foreach (DbParameter parameter in command.Parameters)
        {
            parameters.Add(new CapturedParameter
            {
                Name = parameter.ParameterName,
                DbType = parameter.DbType.ToString(),
                Value = parameter.Value is DBNull ? null : parameter.Value,
                Size = parameter.Size
            });
        }

        scope.Record(new CapturedCommand
        {
            ExecutionApi = api,
            CommandText = command.CommandText,
            Duration = eventData.Duration,
            Failed = failed,
            Parameters = parameters
        });
    }
}
