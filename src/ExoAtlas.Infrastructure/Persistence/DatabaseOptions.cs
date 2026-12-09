namespace ExoAtlas.Infrastructure.Persistence;

public enum DatabaseProvider { Sqlite, Postgres }

public sealed class DatabaseOptions
{
    public const string Section = "Database";
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Sqlite;
    /// <summary>Create the schema on startup when it does not exist (MVP; switch to migrations for production).</summary>
    public bool EnsureCreated { get; set; } = true;
}
