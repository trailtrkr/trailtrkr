using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for trail condition reports.
/// </summary>
/// <remarks>
/// A trail condition report is a specialized Report subtype that shares
/// its primary key with the parent Report entity. Each trail condition
/// report references exactly one standardized condition classification.
///
/// Shared submission information, trail association, geographic location,
/// ownership, visibility, and review status remain within Report.
///
/// Subtype consistency, required trail association, temporal consistency,
/// authorization, and aggregate concurrency are enforced by application
/// services.
/// </remarks>
public class TrailConditionReportConfiguration
    : IEntityTypeConfiguration<TrailConditionReport>
{
    public void Configure(
        EntityTypeBuilder<TrailConditionReport> builder)
    {
        // ------------------------------------------------------------
        // Table mapping and check constraints
        // ------------------------------------------------------------

        builder.ToTable("trail_condition_reports", table =>
        {
            // Require a nonblank description of the observed condition.
            table.HasCheckConstraint(
                "ck_trail_condition_reports_description_not_blank",
                "length(btrim(description)) > 0");

            // Permit unknown observation times while rejecting
            // positive and negative infinity timestamp values.
            table.HasCheckConstraint(
                "ck_trail_condition_reports_observed_at_finite",
                "observed_at IS NULL OR isfinite(observed_at)");
        });

        // ------------------------------------------------------------
        // Primary key
        // ------------------------------------------------------------

        // ReportId is both the primary key and a foreign key to Report.
        // The subtype inherits its identifier from the parent Report.
        builder.HasKey(conditionReport => conditionReport.ReportId)
            .HasName("pk_trail_condition_reports");

        // ------------------------------------------------------------
        // Scalar property mappings
        // ------------------------------------------------------------

        builder.Property(conditionReport => conditionReport.ReportId)
            .HasColumnName("report_id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(conditionReport => conditionReport.ConditionTypeId)
            .HasColumnName("condition_type_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(conditionReport => conditionReport.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(conditionReport => conditionReport.ObservedAt)
            .HasColumnName("observed_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired(false);

        // ------------------------------------------------------------
        // Foreign key relationships
        // ------------------------------------------------------------

        // A trail condition report belongs to exactly one parent Report.
        // Deleting an eligible parent Report cascades to its subtype.
        builder.HasOne(conditionReport => conditionReport.Report)
            .WithOne(report => report.TrailConditionReport)
            .HasForeignKey<TrailConditionReport>(
                conditionReport => conditionReport.ReportId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName(
                "fk_trail_condition_reports_reports_report_id");

        // Multiple trail condition reports may reference the same
        // condition classification. Referenced classifications cannot
        // be deleted while dependent reports exist.
        builder.HasOne(conditionReport => conditionReport.ConditionType)
            .WithMany(conditionType => conditionType.TrailConditionReports)
            .HasForeignKey(
                conditionReport => conditionReport.ConditionTypeId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_trail_condition_reports_condition_types_condition_type_id");

        // ------------------------------------------------------------
        // Secondary indexes
        // ------------------------------------------------------------

        // Support classification-based filtering and foreign key lookups.
        builder.HasIndex(conditionReport => conditionReport.ConditionTypeId)
            .HasDatabaseName(
                "ix_trail_condition_reports_condition_type_id");

        // Support temporal filtering and trail condition recency queries.
        builder.HasIndex(conditionReport => conditionReport.ObservedAt)
            .HasDatabaseName(
                "ix_trail_condition_reports_observed_at");

        // ------------------------------------------------------------
        // Aggregate integrity and concurrency
        // ------------------------------------------------------------

        // The parent Report owns the trail association, review status,
        // visibility, ownership, location, and xmin concurrency token.
        //
        // Application services must enforce the correct ReportType,
        // a nonnull parent TrailId, subtype mutual exclusion, and
        // chronological consistency between observation and submission.
        //
        // Meaningful subtype modifications must participate in an
        // atomic, concurrency-controlled update of the parent Report.
        //
        // No independent concurrency token, database defaults, or
        // seed data are configured for this subtype.
    }
}
