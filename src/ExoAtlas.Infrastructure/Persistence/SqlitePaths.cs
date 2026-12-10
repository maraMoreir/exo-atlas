using Microsoft.Data.Sqlite;

namespace ExoAtlas.Infrastructure.Persistence;

/// <summary>
/// Makes a relative SQLite path independent of the working directory: it is resolved against the repository root
/// (the folder holding ExoAtlas.slnx, searched upwards from the app and the current directory), so the API and
/// the worker always share the same file whether started from the repo root or from their project folders.
/// </summary>
public static class SqlitePaths
{
    public const string RootMarker = "ExoAtlas.slnx";

    public static string Resolve(string connectionString)
    {
        var b = new SqliteConnectionStringBuilder(connectionString);
        var source = b.DataSource;
        if (string.IsNullOrWhiteSpace(source) || source == ":memory:" || source.StartsWith("file:", StringComparison.OrdinalIgnoreCase) || Path.IsPathRooted(source))
            return connectionString;

        var root = FindRoot(Directory.GetCurrentDirectory()) ?? FindRoot(AppContext.BaseDirectory) ?? Directory.GetCurrentDirectory();
        var full = Path.GetFullPath(Path.Combine(root, source));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        b.DataSource = full;
        return b.ToString();
    }

    internal static string? FindRoot(string start)
    {
        for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, RootMarker))) return dir.FullName;
        return null;
    }
}
