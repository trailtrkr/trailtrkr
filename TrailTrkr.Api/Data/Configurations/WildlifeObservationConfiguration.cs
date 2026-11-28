using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the WildlifeObservation entity.
/// Establishes the shared primary key relationship with Report, optional
/// species identification, observation integrity constraints, and indexes
/// supporting species-specific and chronological observation queries.
/// </summary>
public class WildlifeObservationConfiguration
    : IEntityTypeConfiguration<WildlifeObservation>
{
    public void Configure(
        EntityTypeBuilder<WildlifeObservation> builder)
    {
        // ------------------------------------------------------------
        // Table mapping and check constraints
        // ------------------------------------------------------------

        builder.ToTable("wildlife_observations", table =>
        {
            // Require a positive population count when one is provided.
            table.HasCheckConstraint(
                "ck_wildlife_observations_count_positive",
                "count IS NULL OR count > 0");

            // Prevent infinite PostgreSQL observation timestamps.
            table.HasCheckConstraint(
                "ck_wildlife_observations_observed_at_finite",
                "isfinite(observed_at)");
        });

        // ------------------------------------------------------------
        // Primary key
        // ------------------------------------------------------------

        // The observation inherits its identifier from its parent Report.
        // ReportId serves as both the primary key and a foreign key.
        builder.HasKey(observation => observation.ReportId)
            .HasName("pk_wildlife_observations");

        // ------------------------------------------------------------
        // Scalar properties
        // ------------------------------------------------------------

        // Shared primary key inherited from the associated Report.
        builder.Property(observation => observation.ReportId)
            .HasColumnName("report_id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Optional reference to an identified species catalog record.
        builder.Property(observation => observation.SpeciesId)
            .HasColumnName("species_id")
            .HasColumnType("uuid")
            .IsRequired(false);

        // Optional preliminary identification supplied by the user.
        // May be retained after a species association is established.
        builder.Property(observation => observation.TentativeSpeciesName)
            .HasColumnName("tentative_species_name")
            .HasMaxLength(255)
            .HasColumnType("character varying(255)")
            .IsRequired(false);

        // Optional number of individuals observed.
        // NULL represents an unknown population count.
        builder.Property(observation => observation.Count)
            .HasColumnName("count")
            .HasColumnType("integer")
            .IsRequired(false);

        // Application-validated UTC timestamp of the actual observation.
        builder.Property(observation => observation.ObservedAt)
            .HasColumnName("observed_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // Optional supplemental observation information.
        builder.Property(observation => observation.Notes)
            .HasColumnName("notes")
            .HasColumnType("text")
            .IsRequired(false);

        // Observation-level sensitivity classification.
        // False indicates that the observation has not been flagged.
        builder.Property(observation => observation.IsSensitive)
            .HasColumnName("is_sensitive")
            .HasColumnType("boolean")
            .ValueGeneratedNever()
            .IsRequired();

        // Observation-level invasive classification.
        // False does not establish a confirmed noninvasive classification.
        builder.Property(observation => observation.IsInvasive)
            .HasColumnName("is_invasive")
            .HasColumnType("boolean")
            .ValueGeneratedNever()
            .IsRequired();

        // ------------------------------------------------------------
        // Aggregate concurrency
        // ------------------------------------------------------------

        // Concurrency is managed through the parent Report's xmin token.
        // Application services must update the parent Report within the
        // same transaction as meaningful observation modifications.
        // No independent observation concurrency token is introduced.

        // ------------------------------------------------------------
        // Foreign key relationships
        // ------------------------------------------------------------

        // Required shared primary key relationship with Report.
        // Deleting an eligible parent Report deletes its observation.
        builder.HasOne(observation => observation.Report)
            .WithOne(report => report.WildlifeObservation)
            .HasForeignKey<WildlifeObservation>(
                observation => observation.ReportId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName(
                "fk_wildlife_observations_reports_report_id");

        // Optional species association.
        // Prevent deletion of referenced species without silently
        // clearing existing observation identifications.
        builder.HasOne(observation => observation.Species)
            .WithMany(species => species.WildlifeObservations)
            .HasForeignKey(observation => observation.SpeciesId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.ClientNoAction)
            .HasConstraintName(
                "fk_wildlife_observations_species_species_id");

        // The incoming ObservationMedia relationship is configured
        // within ObservationMediaConfiguration.

        // ------------------------------------------------------------
        // Unique indexes
        // ------------------------------------------------------------

        // No additional unique indexes are required.
        // The shared primary key already guarantees observation
        // uniqueness for each associated Report.

        // ------------------------------------------------------------
        // Standard indexes
        // ------------------------------------------------------------

        // Support species-specific observation history and date-range
        // queries while providing leading-column foreign key coverage.
        builder.HasIndex(observation => new
            {
                observation.SpeciesId,
                observation.ObservedAt
            })
            .HasDatabaseName(
                "ix_wildlife_observations_species_observed_at");

        // Support chronological queries across all wildlife observations,
        // including observations without an identified species.
        builder.HasIndex(observation => observation.ObservedAt)
            .HasDatabaseName(
                "ix_wildlife_observations_observed_at");
    }
}
