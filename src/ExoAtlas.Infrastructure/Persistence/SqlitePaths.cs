using Microsoft.Data.Sqlite;

namespace ExoAtlas.Infrastructure.Persistence;

/// <summary>
/// Resolves a relative SQLite path against the repository root (the folder holding ExoAtlas.slnx),
/// so the API and the worker share the same file whatever their working directory.
/// </summary>
public static class SqlitePaths
{
    public const string RootMarker = "ExoAtlas.slnx";

    public static string Resolve(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        var dataSource = builder.DataSource;
        if (!IsRelativeFilePath(dataSource))
            return connectionString;

        var rootDirectory = FindRoot(Directory.GetCurrentDirectory())
            ?? FindRoot(AppContext.BaseDirectory)
            ?? Directory.GetCurrentDirectory();
        var fullPath = Path.GetFullPath(Path.Combine(rootDirectory, dataSource));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        builder.DataSource = fullPath;
        return builder.ToString();
    }

    internal static string? FindRoot(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, RootMarker)))
                return directory.FullName;
        }
        return null;
    }

    private static bool IsRelativeFilePath(string? dataSource) =>
        !string.IsNullOrWhiteSpace(dataSource)
        && dataSource != ":memory:"
        && !dataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase)
        && !Path.IsPathRooted(dataSource);
}
