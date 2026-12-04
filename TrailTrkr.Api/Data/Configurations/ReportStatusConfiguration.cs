using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the ReportStatus
/// entity, including its primary key, scalar attributes,
/// status code constraints, and code uniqueness.
/// </summary>
public class ReportStatusConfiguration
    : IEntityTypeConfiguration<ReportStatus>
{
    public void Configure(
        EntityTypeBuilder<ReportStatus> builder)
    {
        // -----------------------------------------------------
        // Table mapping and check constraints
        // -----------------------------------------------------

        builder.ToTable("report_statuses", table =>
        {
            // Report status identifiers must not be empty GUIDs.
            table.HasCheckConstraint(
                "ck_report_statuses_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Status codes must contain non-space characters.
            table.HasCheckConstraint(
                "ck_report_statuses_code_not_blank",
                "length(btrim(code)) > 0");

            // Status codes must begin with an uppercase ASCII
            // letter and contain only uppercase ASCII letters,
            // digits, and underscores.
            //
            // Explicit C collation provides predictable ASCII
            // character range validation without changing the
            // column's configured collation.
            table.HasCheckConstraint(
                "ck_report_statuses_code_format",
                "code COLLATE \"C\" ~ '^[A-Z][A-Z0-9_]*$'");

            // Status display names must contain non-space
            // characters.
            table.HasCheckConstraint(
                "ck_report_statuses_name_not_blank",
                "length(btrim(name)) > 0");
        });

        // -----------------------------------------------------
        // Primary key
        // -----------------------------------------------------

        builder.HasKey(reportStatus => reportStatus.Id)
            .HasName("pk_report_statuses");

        // -----------------------------------------------------
        // Scalar properties
        // -----------------------------------------------------

        // Permanent application-managed status identifier.
        // Initial status records will use stable identifiers
        // established during seed initialization.
        builder.Property(reportStatus => reportStatus.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Required stable machine-readable status code.
        //
        // Established status codes and their underlying
        // business meanings must be preserved to maintain
        // historical review integrity.
        builder.Property(reportStatus => reportStatus.Code)
            .HasColumnName("code")
            .HasMaxLength(50)
            .HasColumnType("character varying(50)")
            .IsRequired();

        // Required human-readable status name.
        // Display names are not required to be unique.
        builder.Property(reportStatus => reportStatus.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .HasColumnType("character varying(100)")
            .IsRequired();

        // Optional explanatory information associated with
        // the review status.
        builder.Property(reportStatus => reportStatus.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired(false);

        // -----------------------------------------------------
        // Foreign key relationships
        // -----------------------------------------------------

        // ReportStatus is the principal entity in three
        // required foreign key relationships:
        //
        // 1. Report.ReportStatusId
        // 2. ReportReview.PreviousStatusId
        // 3. ReportReview.NewStatusId
        //
        // These relationships are configured exclusively
        // within ReportConfiguration and
        // ReportReviewConfiguration, following the
        // dependent-entity relationship ownership convention.
        //
        // All three relationships use Restrict deletion
        // behavior to preserve current report state and
        // historical review integrity.
        //
        // ReportStatus remains independent of ReportType.

        // -----------------------------------------------------
        // Unique indexes
        // -----------------------------------------------------

        // Enforce status code uniqueness and support efficient
        // status resolution by stable machine-readable code.
        builder.HasIndex(reportStatus => reportStatus.Code)
            .IsUnique()
            .HasDatabaseName("ux_report_statuses_code");

        // -----------------------------------------------------
        // Standard and composite indexes
        // -----------------------------------------------------

        // No additional indexes are required. The primary key
        // and unique status code index support the intended
        // status lookup operations.
    }
}
