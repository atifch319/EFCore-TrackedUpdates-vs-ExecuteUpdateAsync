DECLARE @ClinicId int = 10;
DECLARE @CutoffUtc datetime2(7) = '2026-12-01T00:00:00';
DECLARE @UpdatedAtUtc datetime2(7) = '2026-12-15T12:00:00';

SELECT
    SUM(CASE WHEN ClinicId = @ClinicId AND AppointmentStatus = 5 AND UpdatedAtUtc = @UpdatedAtUtc AND AppointmentDate < @CutoffUtc AND IsDeleted = 0 THEN 1 ELSE 0 END) AS ExpiredUpdatedRows,
    SUM(CASE WHEN ClinicId = @ClinicId AND AppointmentStatus = 1 AND AppointmentDate < @CutoffUtc AND IsDeleted = 0 THEN 1 ELSE 0 END) AS RemainingEligiblePending,
    SUM(CASE WHEN ClinicId <> @ClinicId AND AppointmentStatus = 5 AND UpdatedAtUtc = @UpdatedAtUtc THEN 1 ELSE 0 END) AS OtherClinicChanged,
    SUM(CASE WHEN IsDeleted = 1 AND AppointmentStatus = 5 AND UpdatedAtUtc = @UpdatedAtUtc THEN 1 ELSE 0 END) AS SoftDeletedChanged,
    SUM(CASE WHEN AppointmentStatus = 3 AND UpdatedAtUtc = @UpdatedAtUtc THEN 1 ELSE 0 END) AS CompletedChanged
FROM Scheduling.Appointments;
GO
