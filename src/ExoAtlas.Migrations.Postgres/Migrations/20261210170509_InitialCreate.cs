using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ExoAtlas.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261210170509_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

        migrationBuilder.CreateTable(
            name: "host_stars",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SearchName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SpectralType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                SpectralClass = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: true),
                EffectiveTempK = table.Column<double>(type: "double precision", nullable: true),
                RadiusSun = table.Column<double>(type: "double precision", nullable: true),
                MassSun = table.Column<double>(type: "double precision", nullable: true),
                LuminositySun = table.Column<double>(type: "double precision", nullable: true),
                Metallicity = table.Column<double>(type: "double precision", nullable: true),
                DistanceParsecs = table.Column<double>(type: "double precision", nullable: true),
                DistanceLightYears = table.Column<double>(type: "double precision", nullable: true),
                RightAscensionDeg = table.Column<double>(type: "double precision", nullable: true),
                DeclinationDeg = table.Column<double>(type: "double precision", nullable: true),
                StarsInSystem = table.Column<int>(type: "integer", nullable: true),
                PlanetsInSystem = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_host_stars", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "import_runs",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                RowsRead = table.Column<int>(type: "integer", nullable: false),
                RowsRejected = table.Column<int>(type: "integer", nullable: false),
                PlanetsInserted = table.Column<int>(type: "integer", nullable: false),
                PlanetsUpdated = table.Column<int>(type: "integer", nullable: false),
                MediaTopicsSucceeded = table.Column<int>(type: "integer", nullable: false),
                MediaTopicsFailed = table.Column<int>(type: "integer", nullable: false),
                SourceWatermark = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Error = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_import_runs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "media_assets",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                NasaId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Topic = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                PreviewUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                DetailsUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Center = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                DateCreated = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Rank = table.Column<int>(type: "integer", nullable: false),
                RefreshedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_media_assets", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "exoplanets",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SearchName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                HostStarId = table.Column<int>(type: "integer", nullable: false),
                DiscoveryMethod = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                DiscoveryYear = table.Column<int>(type: "integer", nullable: true),
                DiscoveryFacility = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                RadiusEarth = table.Column<double>(type: "double precision", nullable: true),
                MassEarth = table.Column<double>(type: "double precision", nullable: true),
                OrbitalPeriodDays = table.Column<double>(type: "double precision", nullable: true),
                SemiMajorAxisAu = table.Column<double>(type: "double precision", nullable: true),
                Eccentricity = table.Column<double>(type: "double precision", nullable: true),
                EquilibriumTempK = table.Column<double>(type: "double precision", nullable: true),
                InsolationEarth = table.Column<double>(type: "double precision", nullable: true),
                DistanceParsecs = table.Column<double>(type: "double precision", nullable: true),
                DistanceLightYears = table.Column<double>(type: "double precision", nullable: true),
                HabitabilityValue = table.Column<double>(type: "double precision", nullable: true),
                HabitabilityClass = table.Column<int>(type: "integer", nullable: false),
                HabitabilityTemperatureComponent = table.Column<double>(type: "double precision", nullable: true),
                HabitabilityEnergyComponent = table.Column<double>(type: "double precision", nullable: true),
                HabitabilitySizeComponent = table.Column<double>(type: "double precision", nullable: true),
                HabitabilityMissingFields = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                RadiusVsEarth = table.Column<double>(type: "double precision", nullable: true),
                RadiusVsJupiter = table.Column<double>(type: "double precision", nullable: true),
                MassVsEarth = table.Column<double>(type: "double precision", nullable: true),
                MassVsJupiter = table.Column<double>(type: "double precision", nullable: true),
                PeriodVsEarth = table.Column<double>(type: "double precision", nullable: true),
                PeriodVsJupiter = table.Column<double>(type: "double precision", nullable: true),
                SemiMajorAxisVsEarth = table.Column<double>(type: "double precision", nullable: true),
                SemiMajorAxisVsJupiter = table.Column<double>(type: "double precision", nullable: true),
                DerivedFields = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                MediaTopics = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                SourceUpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ImportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_exoplanets", x => x.Id);
                table.ForeignKey(
                    name: "FK_exoplanets_host_stars_HostStarId",
                    column: x => x.HostStarId,
                    principalTable: "host_stars",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_DiscoveryMethod_DiscoveryYear",
            table: "exoplanets",
            columns: new[] { "DiscoveryMethod", "DiscoveryYear" });

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_DiscoveryYear",
            table: "exoplanets",
            column: "DiscoveryYear");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_DistanceLightYears",
            table: "exoplanets",
            column: "DistanceLightYears");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_EquilibriumTempK",
            table: "exoplanets",
            column: "EquilibriumTempK");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_HabitabilityClass_HabitabilityValue",
            table: "exoplanets",
            columns: new[] { "HabitabilityClass", "HabitabilityValue" });

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_HabitabilityValue",
            table: "exoplanets",
            column: "HabitabilityValue");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_HostStarId",
            table: "exoplanets",
            column: "HostStarId");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_InsolationEarth",
            table: "exoplanets",
            column: "InsolationEarth");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_MassEarth",
            table: "exoplanets",
            column: "MassEarth");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_Name",
            table: "exoplanets",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_OrbitalPeriodDays",
            table: "exoplanets",
            column: "OrbitalPeriodDays");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_RadiusEarth",
            table: "exoplanets",
            column: "RadiusEarth");

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_SearchName",
            table: "exoplanets",
            column: "SearchName")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_exoplanets_SemiMajorAxisAu",
            table: "exoplanets",
            column: "SemiMajorAxisAu");

        migrationBuilder.CreateIndex(
            name: "IX_host_stars_Name",
            table: "host_stars",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_host_stars_SearchName",
            table: "host_stars",
            column: "SearchName")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_host_stars_SpectralClass",
            table: "host_stars",
            column: "SpectralClass");

        migrationBuilder.CreateIndex(
            name: "IX_media_assets_Topic_NasaId",
            table: "media_assets",
            columns: new[] { "Topic", "NasaId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_media_assets_Topic_Rank",
            table: "media_assets",
            columns: new[] { "Topic", "Rank" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "exoplanets");

        migrationBuilder.DropTable(
            name: "import_runs");

        migrationBuilder.DropTable(
            name: "media_assets");

        migrationBuilder.DropTable(
            name: "host_stars");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
    }
}
