/*
    Deterministic seed entry point.
    Example:
        EXEC Scheduling.SeedAppointments @TotalRows = 1000000, @MatchingRows = 10000, @Seed = 20261201;
*/
EXEC Scheduling.SeedAppointments @TotalRows = 10000, @MatchingRows = 1000, @Seed = 20261201;
GO
