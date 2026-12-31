namespace AppointmentUpdate.Core.Enums;

public enum UpdateStrategy
{
    Tracked = 1,
    ExecuteUpdate = 2,
    ParameterizedRawSql = 3,
    ChunkedExecuteUpdate = 4
}
