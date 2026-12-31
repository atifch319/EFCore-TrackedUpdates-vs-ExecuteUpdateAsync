using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Core.Models;

namespace AppointmentUpdate.Core.Interfaces;

public interface IAppointmentUpdateService
{
    UpdateStrategy Strategy { get; }

    Task<ExpireAppointmentsResult> ExpireOverduePendingAsync(
        ExpireAppointmentsRequest request,
        CancellationToken cancellationToken = default);
}
