using AppointmentUpdate.Core.Enums;

namespace AppointmentUpdate.Core.Entities;

public sealed class Appointment
{
    public long AppointmentId { get; set; }

    public int ClinicId { get; set; }

    public long PatientId { get; set; }

    public int ProviderId { get; set; }

    public DateTime AppointmentDate { get; set; }

    public AppointmentStatus AppointmentStatus { get; set; }

    public int AppointmentTypeId { get; set; }

    public string? VisitReason { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public bool IsDeleted { get; set; }

    public void Expire(DateTime updatedAtUtc)
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("Soft-deleted appointments cannot be expired.");
        }

        if (AppointmentStatus != AppointmentStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Only pending appointments can expire. Current status is {AppointmentStatus}.");
        }

        AppointmentStatus = AppointmentStatus.Expired;
        UpdatedAtUtc = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc);
    }
}
