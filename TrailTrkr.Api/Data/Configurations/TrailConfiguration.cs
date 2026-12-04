using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the Trail entity,
/// including its primary key, scalar attributes, external
/// sourcing relationship, spatial mappings, check constraints,
/// and database indexes.
/// </summary>
public class TrailConfiguration
    : IEntityTypeConfiguration<Trail>
{
    public void Configure(
        EntityTypeBuilder<Trail> builder)
    {
        // -----------------------------------------------------
        // Table mapping and check constraints
        // -----------------------------------------------------

        builder.ToTable("trails", table =>
        {
            // Trail identifiers must not be empty GUIDs.
            table.HasCheckConstraint(
                "ck_trails_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Trail names must contain non-space characters.
            table.HasCheckConstraint(
                "ck_trails_name_not_blank",
                "length(btrim(name)) > 0");

            // External sourcing attributes must either both be
            // absent or both contain valid values.
            table.HasCheckConstraint(
                "ck_trails_external_source_consistency",
                "(" +
                    "trail_source_id IS NULL " +
                    "AND external_trail_id IS NULL" +
                ") OR (" +
                    "trail_source_id IS NOT NULL " +
                    "AND external_trail_id IS NOT NULL " +
                    "AND length(btrim(external_trail_id)) > 0" +
                ")");

            // Reported trail length is optional, but supplied
            // measurements must be positive and finite.
            table.HasCheckConstraint(
                "ck_trails_length_miles_positive",
                "length_miles IS NULL OR (" +
                    "length_miles > 0 " +
                    "AND length_miles <> 'NaN'::numeric" +
                ")");

            // Restrict difficulty to the supported enumeration
            // values: Unknown, Easy, Moderate, and Hard.
            table.HasCheckConstraint(
                "ck_trails_difficulty_valid",
                "difficulty IN (0, 1, 2, 3)");

            // The required trailhead must be a nonempty point
            // within valid geographic coordinate boundaries.
            table.HasCheckConstraint(
                "ck_trails_trailhead_valid",
                "NOT ST_IsEmpty(trailhead) " +
                "AND ST_X(trailhead) BETWEEN -180 AND 180 " +
                "AND ST_Y(trailhead) BETWEEN -90 AND 90");

            // An optional path must be a valid, nonempty
            // LineString containing at least two coordinate
            // positions within geographic coordinate boundaries.
            //
            // Valid self-intersecting paths are permitted.
            table.HasCheckConstraint(
                "ck_trails_path_valid",
                "path IS NULL OR (" +
                    "NOT ST_IsEmpty(path) " +
                    "AND ST_IsValid(path) " +
                    "AND ST_NPoints(path) >= 2 " +
                    "AND ST_XMin(Box3D(path)) >= -180 " +
                    "AND ST_XMax(Box3D(path)) <= 180 " +
                    "AND ST_YMin(Box3D(path)) >= -90 " +
                    "AND ST_YMax(Box3D(path)) <= 90" +
                ")");

            // Lifecycle timestamps must not contain PostgreSQL
            // positive or negative infinity values.
            table.HasCheckConstraint(
                "ck_trails_timestamps_finite",
                "isfinite(created_at) AND isfinite(updated_at)");

            // A trail cannot be updated before its creation.
            table.HasCheckConstraint(
                "ck_trails_timestamp_order",
                "updated_at >= created_at");
        });

        // -----------------------------------------------------
        // Primary key
        // -----------------------------------------------------

        builder.HasKey(trail => trail.Id)
            .HasName("pk_trails");

        // -----------------------------------------------------
        // Scalar properties
        // -----------------------------------------------------

        // Permanent application-generated trail identifier.
        builder.Property(trail => trail.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Optional external trail provider identifier.
        builder.Property(trail => trail.TrailSourceId)
            .HasColumnName("trail_source_id")
            .HasColumnType("uuid")
            .IsRequired(false);

        // Optional provider-specific trail identifier.
        // External identifiers are preserved as strings.
        builder.Property(trail => trail.ExternalTrailId)
            .HasColumnName("external_trail_id")
            .HasMaxLength(255)
            .HasColumnType("character varying(255)")
            .IsRequired(false);

        // Optional owning user for user-created custom trails.
        builder.Property(trail => trail.OwnerUserId)
            .HasColumnName("owner_user_id")
            .HasColumnType("uuid")
            .IsRequired(false);

        // Whether a custom trail is shared publicly with other users.
        builder.Property(trail => trail.IsShared)
            .HasColumnName("is_shared")
            .HasColumnType("boolean")
            .HasDefaultValue(false)
            .ValueGeneratedNever()
            .IsRequired();

        // Required trail display name.
        builder.Property(trail => trail.Name)
            .HasColumnName("name")
            .HasMaxLength(200)
            .HasColumnType("character varying(200)")
            .IsRequired();

        // Optional descriptive information about the trail.
        builder.Property(trail => trail.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired(false);

        // Optional park or region label for custom routes.
        builder.Property(trail => trail.ParkOrRegion)
            .HasColumnName("park_or_region")
            .HasMaxLength(200)
            .HasColumnType("character varying(200)")
            .IsRequired(false);

        // Optional elevation gain in feet for custom routes.
        builder.Property(trail => trail.ElevationGainFeet)
            .HasColumnName("elevation_gain_feet")
            .HasColumnType("integer")
            .IsRequired(false);

        // Optional estimated hike duration in minutes for custom routes.
        builder.Property(trail => trail.EstimatedDurationMinutes)
            .HasColumnName("estimated_duration_minutes")
            .HasColumnType("integer")
            .IsRequired(false);

        // Tags associated with the trail.
        builder.Property(trail => trail.Tags)
            .HasColumnName("tags")
            .HasColumnType("text[]")
            .HasDefaultValueSql("'{}'::text[]")
            .IsRequired();

        // Optional reported trail length in miles.
        // This value is independent of calculated path length.
        builder.Property(trail => trail.LengthMiles)
            .HasColumnName("length_miles")
            .HasPrecision(10, 3)
            .HasColumnType("numeric(10,3)")
            .IsRequired(false);

        // Required difficulty classification stored as an
        // integer using the approved enumeration values.
        builder.Property(trail => trail.Difficulty)
            .HasColumnName("difficulty")
            .HasConversion<int>()
            .HasColumnType("integer")
            .ValueGeneratedNever()
            .IsRequired();

        // Required designated trailhead represented by a
        // two-dimensional WGS 84 point.
        builder.Property(trail => trail.Trailhead)
            .HasColumnName("trailhead")
            .HasColumnType("geometry(Point,4326)")
            .IsRequired();

        // Optional continuous trail route represented by a
        // two-dimensional WGS 84 LineString.
        //
        // The designated trailhead is not required to match
        // the first coordinate of the path.
        builder.Property(trail => trail.Path)
            .HasColumnName("path")
            .HasColumnType("geometry(LineString,4326)")
            .IsRequired(false);

        // Original application-managed UTC creation timestamp.
        builder.Property(trail => trail.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // Most recent application-managed UTC modification
        // timestamp.
        builder.Property(trail => trail.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // -----------------------------------------------------
        // Foreign key relationships
        // -----------------------------------------------------

        // A trail may optionally reference an external provider.
        //
        // Deleting a provider must not automatically delete its
        // trails or clear their existing foreign key values.
        builder.HasOne(trail => trail.TrailSource)
            .WithMany(source => source.Trails)
            .HasForeignKey(trail => trail.TrailSourceId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.ClientNoAction)
            .HasConstraintName(
                "fk_trails_trail_sources_trail_source_id");

        // A custom trail may optionally reference its owning user.
        builder.HasOne(trail => trail.OwnerUser)
            .WithMany()
            .HasForeignKey(trail => trail.OwnerUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_trails_asp_net_users_owner_user_id");

        // Trail is the principal entity in its relationships
        // with Report, OfficialTrailNotice, and
        // TrailSafetyAssessment.
        //
        // Those relationships are configured exclusively within
        // their respective dependent entity configurations.

        // -----------------------------------------------------
        // Unique indexes
        // -----------------------------------------------------

        // External identifiers must be unique within their
        // respective providers.
        //
        // Independently created trails are excluded from this
        // partial composite unique index.
        builder.HasIndex(trail => new
            {
                trail.TrailSourceId,
                trail.ExternalTrailId
            })
            .IsUnique()
            .HasFilter(
                "trail_source_id IS NOT NULL " +
                "AND external_trail_id IS NOT NULL")
            .HasDatabaseName("ux_trails_source_external_id");

        // -----------------------------------------------------
        // Standard and composite indexes
        // -----------------------------------------------------

        // Support provider-based trail retrieval and foreign
        // key referential integrity checks.
        builder.HasIndex(trail => trail.TrailSourceId)
            .HasDatabaseName("ix_trails_trail_source_id");

        // Support owner-scoped custom trail queries.
        builder.HasIndex(trail => trail.OwnerUserId)
            .HasDatabaseName("ix_trails_owner_user_id");

        // Support compatible trail name lookup and sorting
        // operations. Trail names are not globally unique.
        builder.HasIndex(trail => trail.Name)
            .HasDatabaseName("ix_trails_name");

        // -----------------------------------------------------
        // Spatial indexes
        // -----------------------------------------------------

        // Support geographic trailhead discovery and compatible
        // spatial filtering operations.
        builder.HasIndex(trail => trail.Trailhead)
            .HasMethod("gist")
            .HasDatabaseName("ix_trails_trailhead_gist");

        // Support spatial filtering and intersection queries
        // involving available trail route geometries.
        builder.HasIndex(trail => trail.Path)
            .HasMethod("gist")
            .HasDatabaseName("ix_trails_path_gist");
    }
}
