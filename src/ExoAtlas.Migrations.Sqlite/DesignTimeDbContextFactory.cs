using ExoAtlas.Infrastructure;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ExoAtlas.Migrations.Sqlite;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ExoAtlasDbContext>
{
    public ExoAtlasDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<ExoAtlasDbContext>();
        DependencyInjection.ConfigureProvider(builder, DatabaseProvider.Sqlite, "Data Source=design-time.db");
        return new ExoAtlasDbContext(builder.Options);
    }
}
