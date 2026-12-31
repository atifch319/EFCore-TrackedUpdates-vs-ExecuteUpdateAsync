SET STATISTICS XML ON;
SET STATISTICS IO ON;
SET STATISTICS TIME ON;

UPDATE a
SET
    a.AppointmentStatus = 5,
    a.UpdatedAtUtc = '2026-12-15T12:00:00'
FROM Scheduling.Appointments AS a
WHERE
    a.ClinicId = 10
    AND a.AppointmentStatus = 1
    AND a.AppointmentDate < '2026-12-01T00:00:00'
    AND a.IsDeleted = 0;

SET STATISTICS XML OFF;
SET STATISTICS IO OFF;
SET STATISTICS TIME OFF;
GO
