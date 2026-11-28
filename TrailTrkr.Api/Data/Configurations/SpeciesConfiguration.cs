using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the Species entity.
/// Establishes scientific name uniqueness, descriptive attribute
/// mappings, timestamp integrity, and application-managed identifiers.
/// </summary>
public class SpeciesConfiguration : IEntityTypeConfiguration<Species>
{
    public void Configure(EntityTypeBuilder<Species> builder)
    {
        // ------------------------------------------------------------
        // Table mapping and check constraints
        // ------------------------------------------------------------

        builder.ToTable("species", table =>
        {
            // Prevent the use of an empty UUID as a species identifier.
            table.HasCheckConstraint(
                "ck_species_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Require a nonblank scientific name.
            table.HasCheckConstraint(
                "ck_species_scientific_name_not_blank",
                "length(btrim(scientific_name)) > 0");

            // Prevent infinite PostgreSQL timestamp values.
            table.HasCheckConstraint(
                "ck_species_timestamps_finite",
                "isfinite(created_at) AND isfinite(updated_at)");

            // Ensure modification cannot precede creation.
            table.HasCheckConstraint(
                "ck_species_timestamp_order",
                "updated_at >= created_at");
        });

        // ------------------------------------------------------------
        // Primary key
        // ------------------------------------------------------------

        builder.HasKey(species => species.Id)
            .HasName("pk_species");

        // ------------------------------------------------------------
        // Scalar properties
        // ------------------------------------------------------------

        // Application-generated species identifier.
        builder.Property(species => species.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Canonical scientific name used for species identification.
        builder.Property(species => species.ScientificName)
            .HasColumnName("scientific_name")
            .HasMaxLength(255)
            .HasColumnType("character varying(255)")
            .IsRequired();

        // Optional, nonunique common species name.
        builder.Property(species => species.CommonName)
            .HasColumnName("common_name")
            .HasMaxLength(255)
            .HasColumnType("character varying(255)")
            .IsRequired(false);

        // Optional broad taxonomic classification.
        builder.Property(species => species.TaxonomicGroup)
            .HasColumnName("taxonomic_group")
            .HasMaxLength(100)
            .HasColumnType("character varying(100)")
            .IsRequired(false);

        // Optional supplemental species information.
        builder.Property(species => species.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired(false);

        // Application-managed UTC creation timestamp.
        builder.Property(species => species.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // Application-managed UTC modification timestamp.
        builder.Property(species => species.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // ------------------------------------------------------------
        // Foreign key relationships
        // ------------------------------------------------------------

        // Species has no outgoing foreign keys.
        // The incoming optional relationship from WildlifeObservation
        // is configured in WildlifeObservationConfiguration.

        // ------------------------------------------------------------
        // Unique indexes
        // ------------------------------------------------------------

        // Prevent duplicate scientific names within the species catalog.
        builder.HasIndex(species => species.ScientificName)
            .IsUnique()
            .HasDatabaseName("ux_species_scientific_name");

        // ------------------------------------------------------------
        // Standard indexes
        // ------------------------------------------------------------

        // No additional standard indexes are currently required.
    }
}
