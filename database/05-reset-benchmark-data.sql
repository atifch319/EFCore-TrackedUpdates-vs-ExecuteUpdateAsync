UPDATE a
SET
    a.AppointmentStatus = r.OriginalStatus,
    a.UpdatedAtUtc = r.OriginalUpdatedAtUtc
FROM Scheduling.Appointments AS a
INNER JOIN Scheduling.BenchmarkRestore AS r
    ON r.AppointmentId = a.AppointmentId
WHERE a.AppointmentStatus <> r.OriginalStatus
   OR ISNULL(a.UpdatedAtUtc, '19000101') <> ISNULL(r.OriginalUpdatedAtUtc, '19000101');
GO
