using AppointmentUpdate.Core.Entities;
using AppointmentUpdate.Core.Enums;
using AppointmentUpdate.Infrastructure.Persistence;

namespace AppointmentUpdate.Infrastructure.Services;

public static class AppointmentQuery
{
    public static IQueryable<Appointment> EligibleForExpiration(
        AppointmentDbContext db,
        int clinicId,
        DateTime cutoffUtc)
    {
        return db.Appointments.Where(a =>
            a.ClinicId == clinicId &&
            a.AppointmentStatus == AppointmentStatus.Pending &&
            a.AppointmentDate < cutoffUtc &&
            !a.IsDeleted);
    }
}
