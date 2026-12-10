using ExoAtlas.Domain.Imports;
using ExoAtlas.Domain.Media;
using ExoAtlas.Domain.Planets;
using Microsoft.EntityFrameworkCore;

namespace ExoAtlas.Infrastructure.Persistence;

public class ExoAtlasDbContext(DbContextOptions<ExoAtlasDbContext> options) : DbContext(options)
{
    public DbSet<Exoplanet> Exoplanets => Set<Exoplanet>();
    public DbSet<HostStar> HostStars => Set<HostStar>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();

    private const string TrigramExtension = "pg_trgm";
    private const string TrigramOperators = "gin_trgm_ops";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var usesPostgres = Database.IsNpgsql();
        if (usesPostgres)
            modelBuilder.HasPostgresExtension(TrigramExtension);

        modelBuilder.Entity<HostStar>(entity =>
        {
            entity.ToTable("host_stars");
            entity.Property(star => star.Name).HasMaxLength(200);
            entity.Property(star => star.SearchName).HasMaxLength(200);
            entity.Property(star => star.SpectralType).HasMaxLength(64);
            entity.Property(star => star.SpectralClass).HasMaxLength(1);
            entity.HasIndex(star => star.Name).IsUnique();
            entity.HasIndex(star => star.SpectralClass);
            if (usesPostgres)
                entity.HasIndex(star => star.SearchName).HasMethod("gin").HasOperators(TrigramOperators);
            else
                entity.HasIndex(star => star.SearchName);
        });

        modelBuilder.Entity<Exoplanet>(entity =>
        {
            entity.ToTable("exoplanets");
            entity.Property(planet => planet.Name).HasMaxLength(200);
            entity.Property(planet => planet.SearchName).HasMaxLength(200);
            entity.Property(planet => planet.DiscoveryMethod).HasMaxLength(100);
            entity.Property(planet => planet.DiscoveryFacility).HasMaxLength(200);
            entity.Property(planet => planet.HabitabilityMissingFields).HasMaxLength(200);
            entity.Property(planet => planet.HabitabilityInsolationComponent).HasColumnName("HabitabilityEnergyComponent");
            entity.Property(planet => planet.DerivedFields).HasMaxLength(200);
            entity.Property(planet => planet.MediaTopics).HasMaxLength(200);
            entity.Ignore(planet => planet.Habitability);
            entity.Ignore(planet => planet.Comparison);
            entity.Ignore(planet => planet.MediaTopicList);
            entity.HasOne(planet => planet.HostStar).WithMany(star => star.Planets).HasForeignKey(planet => planet.HostStarId);

            entity.HasIndex(planet => planet.Name).IsUnique();
            if (usesPostgres)
                entity.HasIndex(planet => planet.SearchName).HasMethod("gin").HasOperators(TrigramOperators);
            else
                entity.HasIndex(planet => planet.SearchName);
            entity.HasIndex(planet => planet.RadiusEarth);
            entity.HasIndex(planet => planet.MassEarth);
            entity.HasIndex(planet => planet.OrbitalPeriodDays);
            entity.HasIndex(planet => planet.SemiMajorAxisAu);
            entity.HasIndex(planet => planet.EquilibriumTempK);
            entity.HasIndex(planet => planet.InsolationEarth);
            entity.HasIndex(planet => planet.DistanceLightYears);
            entity.HasIndex(planet => planet.DiscoveryYear);
            entity.HasIndex(planet => planet.HabitabilityValue);
            entity.HasIndex(planet => new { planet.DiscoveryMethod, planet.DiscoveryYear });
            entity.HasIndex(planet => new { planet.HabitabilityClass, planet.HabitabilityValue });
        });

        modelBuilder.Entity<MediaAsset>(entity =>
        {
            entity.ToTable("media_assets");
            entity.Property(asset => asset.NasaId).HasMaxLength(200);
            entity.Property(asset => asset.Topic).HasMaxLength(64);
            entity.Property(asset => asset.Title).HasMaxLength(500);
            entity.Property(asset => asset.Description).HasMaxLength(4000);
            entity.Property(asset => asset.PreviewUrl).HasMaxLength(1000);
            entity.Property(asset => asset.DetailsUrl).HasMaxLength(1000);
            entity.Property(asset => asset.Center).HasMaxLength(64);
            entity.HasIndex(asset => new { asset.Topic, asset.NasaId }).IsUnique();
            entity.HasIndex(asset => new { asset.Topic, asset.Rank });
        });

        modelBuilder.Entity<ImportRun>(entity =>
        {
            entity.ToTable("import_runs");
            entity.Property(run => run.Kind).HasConversion<string>().HasMaxLength(20);
            entity.Property(run => run.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(run => run.Error).HasMaxLength(4000);
        });
    }
}
