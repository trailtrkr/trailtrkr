using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the ReportType
/// entity, including its primary key, scalar attributes,
/// classification code constraints, and code uniqueness.
/// </summary>
public class ReportTypeConfiguration
    : IEntityTypeConfiguration<ReportType>
{
    public void Configure(
        EntityTypeBuilder<ReportType> builder)
    {
        // -----------------------------------------------------
        // Table mapping and check constraints
        // -----------------------------------------------------

        builder.ToTable("report_types", table =>
        {
            // Report type identifiers must not be empty GUIDs.
            table.HasCheckConstraint(
                "ck_report_types_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Classification codes must contain non-space
            // characters.
            table.HasCheckConstraint(
                "ck_report_types_code_not_blank",
                "length(btrim(code)) > 0");

            // Classification codes must begin with an uppercase
            // ASCII letter and contain only uppercase ASCII
            // letters, digits, and underscores.
            //
            // Explicit C collation provides predictable ASCII
            // character range validation without changing the
            // column's configured collation.
            table.HasCheckConstraint(
                "ck_report_types_code_format",
                "code COLLATE \"C\" ~ '^[A-Z][A-Z0-9_]*$'");

            // Classification display names must contain
            // non-space characters.
            table.HasCheckConstraint(
                "ck_report_types_name_not_blank",
                "length(btrim(name)) > 0");
        });

        // -----------------------------------------------------
        // Primary key
        // -----------------------------------------------------

        builder.HasKey(reportType => reportType.Id)
            .HasName("pk_report_types");

        // -----------------------------------------------------
        // Scalar properties
        // -----------------------------------------------------

        // Permanent application-managed classification
        // identifier. Initial classification records will use
        // stable identifiers established during seed
        // initialization.
        builder.Property(reportType => reportType.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Required stable machine-readable classification code.
        // Ordinary application operations must not modify
        // established classification codes.
        builder.Property(reportType => reportType.Code)
            .HasColumnName("code")
            .HasMaxLength(50)
            .HasColumnType("character varying(50)")
            .IsRequired();

        // Required human-readable classification name.
        // Display names are not required to be unique.
        builder.Property(reportType => reportType.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .HasColumnType("character varying(100)")
            .IsRequired();

        // Optional explanatory information associated with the
        // report classification.
        builder.Property(reportType => reportType.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired(false);

        // -----------------------------------------------------
        // Foreign key relationships
        // -----------------------------------------------------

        // ReportType is the principal entity in the required
        // one-to-many relationship with Report.
        //
        // The relationship is configured exclusively within
        // ReportConfiguration, following the dependent-entity
        // relationship ownership convention.
        //
        // ReportType remains independent of ReportStatus.

        // -----------------------------------------------------
        // Unique indexes
        // -----------------------------------------------------

        // Enforce classification code uniqueness and support
        // efficient classification resolution by stable code.
        builder.HasIndex(reportType => reportType.Code)
            .IsUnique()
            .HasDatabaseName("ux_report_types_code");

        // -----------------------------------------------------
        // Standard and composite indexes
        // -----------------------------------------------------

        // No additional indexes are required. The primary key
        // and unique classification code index support the
        // intended classification lookup operations.
    }
}
