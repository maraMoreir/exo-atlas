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

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<HostStar>(e =>
        {
            e.ToTable("host_stars");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.SpectralType).HasMaxLength(64);
            e.Property(x => x.SpectralClass).HasMaxLength(1);
            e.HasIndex(x => x.Name).IsUnique();
            e.HasIndex(x => x.SpectralClass);
        });

        b.Entity<Exoplanet>(e =>
        {
            e.ToTable("exoplanets");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.SearchName).HasMaxLength(200);
            e.Property(x => x.DiscoveryMethod).HasMaxLength(100);
            e.Property(x => x.DiscoveryFacility).HasMaxLength(200);
            e.Property(x => x.HabitabilityMissingFields).HasMaxLength(200);
            e.Property(x => x.DerivedFields).HasMaxLength(200);
            e.Property(x => x.MediaTopics).HasMaxLength(200);
            e.Ignore(x => x.Habitability);
            e.Ignore(x => x.Comparison);
            e.Ignore(x => x.MediaTopicList);
            e.HasOne(x => x.HostStar).WithMany(h => h.Planets).HasForeignKey(x => x.HostStarId);

            // Read-optimized: one index per filterable/sortable column, plus composites for common combos.
            e.HasIndex(x => x.Name).IsUnique();
            e.HasIndex(x => x.SearchName);
            e.HasIndex(x => x.RadiusEarth);
            e.HasIndex(x => x.MassEarth);
            e.HasIndex(x => x.OrbitalPeriodDays);
            e.HasIndex(x => x.SemiMajorAxisAu);
            e.HasIndex(x => x.EquilibriumTempK);
            e.HasIndex(x => x.InsolationEarth);
            e.HasIndex(x => x.DistanceLightYears);
            e.HasIndex(x => x.DiscoveryYear);
            e.HasIndex(x => x.HabitabilityValue);
            e.HasIndex(x => new { x.DiscoveryMethod, x.DiscoveryYear });
            e.HasIndex(x => new { x.HabitabilityClass, x.HabitabilityValue });
        });

        b.Entity<MediaAsset>(e =>
        {
            e.ToTable("media_assets");
            e.Property(x => x.NasaId).HasMaxLength(200);
            e.Property(x => x.Topic).HasMaxLength(64);
            e.Property(x => x.Title).HasMaxLength(500);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.PreviewUrl).HasMaxLength(1000);
            e.Property(x => x.DetailsUrl).HasMaxLength(1000);
            e.Property(x => x.Center).HasMaxLength(64);
            e.HasIndex(x => new { x.Topic, x.NasaId }).IsUnique();
            e.HasIndex(x => new { x.Topic, x.Rank });
        });

        b.Entity<ImportRun>(e =>
        {
            e.ToTable("import_runs");
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Error).HasMaxLength(4000);
        });
    }
}
