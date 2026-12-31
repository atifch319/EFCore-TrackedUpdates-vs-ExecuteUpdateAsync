namespace AppointmentUpdate.Infrastructure.Options;

public sealed class AppointmentDatabaseOptions
{
    public const string SectionName = "AppointmentDatabase";

    public string ConnectionString { get; set; } =
        "Server=localhost,14336;Database=EFCoreBulkUpdateDemo;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;Encrypt=True;Application Name=EFCoreBulkUpdateDemo";

    public int CommandTimeoutSeconds { get; set; } = 180;

    public int? MaxBatchSize { get; set; }

    public int? MinBatchSize { get; set; }

    public bool EnableRetryOnFailure { get; set; }
}
