IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Scheduling')
BEGIN
    EXEC(N'CREATE SCHEMA Scheduling AUTHORIZATION dbo;');
END
GO

IF OBJECT_ID(N'Scheduling.Appointments', N'U') IS NULL
BEGIN
    CREATE TABLE Scheduling.Appointments
    (
        AppointmentId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Appointments PRIMARY KEY,
        ClinicId int NOT NULL,
        PatientId bigint NOT NULL,
        ProviderId int NOT NULL,
        AppointmentDate datetime2(7) NOT NULL,
        AppointmentStatus int NOT NULL,
        AppointmentTypeId int NOT NULL,
        VisitReason nvarchar(250) NULL,
        Notes nvarchar(1000) NULL,
        CreatedAtUtc datetime2(7) NOT NULL,
        UpdatedAtUtc datetime2(7) NULL,
        RowVersion rowversion NOT NULL,
        IsDeleted bit NOT NULL CONSTRAINT DF_Appointments_IsDeleted DEFAULT (0)
    );
END
GO

IF OBJECT_ID(N'Scheduling.BenchmarkRestore', N'U') IS NULL
BEGIN
    CREATE TABLE Scheduling.BenchmarkRestore
    (
        AppointmentId bigint NOT NULL CONSTRAINT PK_BenchmarkRestore PRIMARY KEY,
        OriginalStatus int NOT NULL,
        OriginalUpdatedAtUtc datetime2(7) NULL
    );
END
GO

IF OBJECT_ID(N'Scheduling.SeedAppointments', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE Scheduling.SeedAppointments AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE Scheduling.SeedAppointments
    @TotalRows int,
    @MatchingRows int,
    @Seed int = 20261201
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @TotalRows < 1
        THROW 50001, 'TotalRows must be positive.', 1;
    IF @MatchingRows < 0 OR @MatchingRows > @TotalRows
        THROW 50002, 'MatchingRows must be between 0 and TotalRows.', 1;

    BEGIN TRAN;

    TRUNCATE TABLE Scheduling.BenchmarkRestore;
    TRUNCATE TABLE Scheduling.Appointments;

    ;WITH n AS
    (
        SELECT TOP (@TotalRows)
            ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
        FROM sys.all_objects AS a
        CROSS JOIN sys.all_objects AS b
        CROSS JOIN sys.all_objects AS c
    )
    INSERT INTO Scheduling.Appointments
    (
        ClinicId,
        PatientId,
        ProviderId,
        AppointmentDate,
        AppointmentStatus,
        AppointmentTypeId,
        VisitReason,
        Notes,
        CreatedAtUtc,
        UpdatedAtUtc,
        IsDeleted
    )
    SELECT
        /* Nonuniform clinic distribution: clinic 10 is over-represented. */
        CASE
            WHEN (n.n + @Seed) % 12 = 0 THEN 10
            WHEN (n.n + @Seed) % 12 IN (1, 2) THEN 3
            WHEN (n.n + @Seed) % 12 IN (3, 4) THEN 7
            ELSE 1 + ((n.n * 17 + @Seed) % 20)
        END AS ClinicId,
        100000 + ((n.n * 13 + @Seed) % 250000) AS PatientId,
        1 + ((n.n * 7 + @Seed) % 40) AS ProviderId,
        DATEADD(MINUTE, (n.n * 37 + @Seed) % (60 * 24 * 180), CONVERT(datetime2(7), '2026-06-01T00:00:00')) AS AppointmentDate,
        CASE
            WHEN (n.n + @Seed) % 20 BETWEEN 0 AND 5 THEN 1  -- Pending 30%
            WHEN (n.n + @Seed) % 20 BETWEEN 6 AND 9 THEN 2  -- Confirmed 20%
            WHEN (n.n + @Seed) % 20 BETWEEN 10 AND 15 THEN 3 -- Completed 30%
            WHEN (n.n + @Seed) % 20 BETWEEN 16 AND 17 THEN 4 -- Canceled 10%
            ELSE 5                                           -- Expired 10%
        END AS AppointmentStatus,
        1 + ((n.n + @Seed) % 6) AS AppointmentTypeId,
        CASE WHEN n.n % 5 = 0 THEN N'Follow-up visit' WHEN n.n % 5 = 1 THEN N'Annual wellness' ELSE N'Synthetic visit reason' END,
        CASE WHEN n.n % 9 = 0 THEN N'Synthetic scheduling note. No real patient information.' ELSE NULL END,
        DATEADD(DAY, -((n.n % 40) + 1), CONVERT(datetime2(7), '2026-12-01T00:00:00')) AS CreatedAtUtc,
        CASE WHEN n.n % 4 = 0 THEN DATEADD(HOUR, n.n % 48, CONVERT(datetime2(7), '2026-11-01T00:00:00')) ELSE NULL END,
        CASE WHEN n.n % 50 = 0 THEN 1 ELSE 0 END AS IsDeleted
    FROM n
    OPTION (MAXDOP 4);

    /* Shape an exact matching cohort for clinic 10. */
    ;WITH candidates AS
    (
        SELECT TOP (@MatchingRows)
            AppointmentId
        FROM Scheduling.Appointments
        WHERE ClinicId <> 11
        ORDER BY AppointmentId
    )
    UPDATE a
    SET
        a.ClinicId = 10,
        a.AppointmentStatus = 1,
        a.AppointmentDate = DATEADD(MINUTE, -(a.AppointmentId % 10000) - 1, CONVERT(datetime2(7), '2026-12-01T00:00:00')),
        a.IsDeleted = 0,
        a.UpdatedAtUtc = NULL
    FROM Scheduling.Appointments AS a
    INNER JOIN candidates AS c ON c.AppointmentId = a.AppointmentId;

    /* Prevent leftover matching rows beyond the requested count. */
    UPDATE a
    SET a.AppointmentStatus = 2
    FROM Scheduling.Appointments AS a
    WHERE a.ClinicId = 10
      AND a.AppointmentStatus = 1
      AND a.AppointmentDate < CONVERT(datetime2(7), '2026-12-01T00:00:00')
      AND a.IsDeleted = 0
      AND a.AppointmentId NOT IN
      (
          SELECT TOP (@MatchingRows) AppointmentId
          FROM Scheduling.Appointments
          WHERE ClinicId = 10
            AND AppointmentStatus = 1
            AND AppointmentDate < CONVERT(datetime2(7), '2026-12-01T00:00:00')
            AND IsDeleted = 0
          ORDER BY AppointmentId
      );

    INSERT INTO Scheduling.BenchmarkRestore (AppointmentId, OriginalStatus, OriginalUpdatedAtUtc)
    SELECT AppointmentId, AppointmentStatus, UpdatedAtUtc
    FROM Scheduling.Appointments
    WHERE ClinicId = 10
      AND AppointmentStatus = 1
      AND AppointmentDate < CONVERT(datetime2(7), '2026-12-01T00:00:00')
      AND IsDeleted = 0;

    COMMIT;
END
GO
