namespace NerdLandia.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply EF Core migrations when the API starts (Development and docker compose).</summary>
    public bool MigrateOnStartup { get; set; }
}
