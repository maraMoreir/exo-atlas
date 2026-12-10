namespace ExoAtlas.Infrastructure.Persistence;

public enum DatabaseProvider { Sqlite, Postgres }

public sealed class DatabaseOptions
{
    public const string Section = "Database";
    public const string SqliteMigrationsAssembly = "ExoAtlas.Migrations.Sqlite";
    public const string PostgresMigrationsAssembly = "ExoAtlas.Migrations.Postgres";

    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Sqlite;
    public bool ApplyMigrations { get; set; } = true;
}
