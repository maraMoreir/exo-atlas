using ExoAtlas.Infrastructure;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ExoAtlas.Migrations.Postgres;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ExoAtlasDbContext>
{
    public ExoAtlasDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<ExoAtlasDbContext>();
        DependencyInjection.ConfigureProvider(builder, DatabaseProvider.Postgres, "Host=localhost;Database=exoatlas_design");
        return new ExoAtlasDbContext(builder.Options);
    }
}
