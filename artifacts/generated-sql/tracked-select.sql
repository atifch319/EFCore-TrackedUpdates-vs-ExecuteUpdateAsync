DECLARE @clinicId int = 10;
DECLARE @cutoffUtc datetime2 = '2026-12-01T00:00:00.0000000Z';

SELECT [a].[AppointmentId], [a].[AppointmentDate], [a].[AppointmentStatus], [a].[AppointmentTypeId], [a].[ClinicId], [a].[CreatedAtUtc], [a].[IsDeleted], [a].[Notes], [a].[PatientId], [a].[ProviderId], [a].[RowVersion], [a].[UpdatedAtUtc], [a].[VisitReason]
FROM [Scheduling].[Appointments] AS [a]
WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[ClinicId] = @clinicId AND [a].[AppointmentStatus] = 1 AND [a].[AppointmentDate] < @cutoffUtc AND [a].[IsDeleted] = CAST(0 AS bit)