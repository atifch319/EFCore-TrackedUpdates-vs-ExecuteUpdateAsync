-- Api=NonQuery; DurationMs=692.157
-- Parameters: @p=5, @p3=12/15/2026 12:00:00 PM, @clinicId=10, @cutoff=12/1/2026 12:00:00 AM
SET NOCOUNT OFF;
UPDATE [a]
SET [a].[AppointmentStatus] = @p,
    [a].[UpdatedAtUtc] = @p3
FROM [Scheduling].[Appointments] AS [a]
WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[ClinicId] = @clinicId AND [a].[AppointmentStatus] = 1 AND [a].[AppointmentDate] < @cutoff AND [a].[IsDeleted] = CAST(0 AS bit)