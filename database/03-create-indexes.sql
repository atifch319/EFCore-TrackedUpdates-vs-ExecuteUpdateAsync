IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Appointments_ClinicId_AppointmentStatus_AppointmentDate'
      AND object_id = OBJECT_ID(N'Scheduling.Appointments')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Appointments_ClinicId_AppointmentStatus_AppointmentDate
        ON Scheduling.Appointments (ClinicId, AppointmentStatus, AppointmentDate)
        INCLUDE (IsDeleted, UpdatedAtUtc, PatientId, ProviderId, AppointmentTypeId);
END
GO
