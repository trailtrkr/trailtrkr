using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the TrailSource
/// entity, including its primary key, scalar attributes,
/// check constraints, and provider name uniqueness.
/// </summary>
public class TrailSourceConfiguration
    : IEntityTypeConfiguration<TrailSource>
{
    public void Configure(
        EntityTypeBuilder<TrailSource> builder)
    {
        // -----------------------------------------------------
        // Table mapping and check constraints
        // -----------------------------------------------------

        builder.ToTable("trail_sources", table =>
        {
            // Trail source identifiers must not be empty GUIDs.
            table.HasCheckConstraint(
                "ck_trail_sources_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Provider names must contain non-space characters.
            table.HasCheckConstraint(
                "ck_trail_sources_name_not_blank",
                "length(btrim(name)) > 0");
        });

        // -----------------------------------------------------
        // Primary key
        // -----------------------------------------------------

        builder.HasKey(source => source.Id)
            .HasName("pk_trail_sources");

        // -----------------------------------------------------
        // Scalar properties
        // -----------------------------------------------------

        // Permanent application-generated provider identifier.
        builder.Property(source => source.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Required canonical provider name.
        builder.Property(source => source.Name)
            .HasColumnName("name")
            .HasMaxLength(150)
            .HasColumnType("character varying(150)")
            .IsRequired();

        // Optional public website associated with the provider.
        // URL format and scheme validation remain application
        // responsibilities.
        builder.Property(source => source.WebsiteUrl)
            .HasColumnName("website_url")
            .HasMaxLength(2048)
            .HasColumnType("character varying(2048)")
            .IsRequired(false);

        // -----------------------------------------------------
        // Foreign key relationships
        // -----------------------------------------------------

        // TrailSource is the principal entity in the optional
        // one-to-many relationship with Trail.
        //
        // The relationship is configured exclusively within
        // TrailConfiguration, following the dependent-entity
        // relationship ownership convention.

        // -----------------------------------------------------
        // Unique indexes
        // -----------------------------------------------------

        // Enforce provider name uniqueness using ordinary
        // database comparison semantics. Canonical naming and
        // broader duplicate detection remain application
        // responsibilities.
        builder.HasIndex(source => source.Name)
            .IsUnique()
            .HasDatabaseName("ux_trail_sources_name");

        // -----------------------------------------------------
        // Standard and composite indexes
        // -----------------------------------------------------

        // No additional indexes are required. The primary key
        // and unique provider name index support the intended
        // identifier and provider name lookup operations.
    }
}
