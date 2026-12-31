namespace AppointmentUpdate.Core.Models;

public sealed class ExpireAppointmentsRequest
{
    public int ClinicId { get; init; }

    public DateTime CutoffUtc { get; init; }

    public DateTime? UpdatedAtUtc { get; init; }
}
