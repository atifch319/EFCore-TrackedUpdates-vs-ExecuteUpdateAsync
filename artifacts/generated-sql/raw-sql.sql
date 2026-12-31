-- Api=NonQuery; DurationMs=900.554
-- Parameters: @p0=5, @p1=12/15/2026 12:00:00 PM, @p2=10, @p3=1, @p4=12/1/2026 12:00:00 AM
UPDATE a
SET
    a.AppointmentStatus = @p0,
    a.UpdatedAtUtc = @p1
FROM Scheduling.Appointments AS a
WHERE
    a.ClinicId = @p2
    AND a.AppointmentStatus = @p3
    AND a.AppointmentDate < @p4
    AND a.IsDeleted = 0