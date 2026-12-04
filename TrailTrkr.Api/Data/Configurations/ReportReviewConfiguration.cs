using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for historical report
/// review records.
///
/// Establishes required scalar mappings, referential integrity,
/// per-report historical sequence uniqueness, temporal validity,
/// and indexes supporting historical review retrieval.
///
/// Review authorization, append-only behavior, historical
/// continuity, and synchronization with the parent report
/// remain application-level responsibilities.
/// </summary>
public class ReportReviewConfiguration
    : IEntityTypeConfiguration<ReportReview>
{
    public void Configure(
        EntityTypeBuilder<ReportReview> builder)
    {
        // -----------------------------------------------------
        // Table mapping and check constraints
        // -----------------------------------------------------

        builder.ToTable("report_reviews", table =>
        {
            // Reject an empty application-generated identifier.
            table.HasCheckConstraint(
                "ck_report_reviews_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Every historical review must have a positive
            // logical sequence within its parent report.
            table.HasCheckConstraint(
                "ck_report_reviews_sequence_positive",
                "review_sequence > 0");

            // Reject PostgreSQL positive and negative infinity
            // timestamp values.
            table.HasCheckConstraint(
                "ck_report_reviews_reviewed_at_finite",
                "isfinite(reviewed_at)");
        });

        // -----------------------------------------------------
        // Primary key
        // -----------------------------------------------------

        builder.HasKey(review => review.Id)
            .HasName("pk_report_reviews");

        // -----------------------------------------------------
        // Scalar attribute mappings
        // -----------------------------------------------------

        builder.Property(review => review.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(review => review.ReportId)
            .HasColumnName("report_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(review => review.ReviewerId)
            .HasColumnName("reviewer_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(review => review.PreviousStatusId)
            .HasColumnName("previous_status_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(review => review.NewStatusId)
            .HasColumnName("new_status_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(review => review.ReviewSequence)
            .HasColumnName("review_sequence")
            .HasColumnType("integer")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(review => review.Comments)
            .HasColumnName("comments")
            .HasColumnType("text")
            .IsRequired(false);

        builder.Property(review => review.ReviewedAt)
            .HasColumnName("reviewed_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // -----------------------------------------------------
        // Foreign key relationships
        // -----------------------------------------------------

        // A historical review belongs to exactly one report.
        // Prevent deletion of a report while historical review
        // records continue to reference it.
        builder.HasOne(review => review.Report)
            .WithMany(report => report.Reviews)
            .HasForeignKey(review => review.ReportId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_report_reviews_reports_report_id");

        // Preserve historical attribution to the reviewer.
        builder.HasOne(review => review.Reviewer)
            .WithMany(user => user.ConductedReviews)
            .HasForeignKey(review => review.ReviewerId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_report_reviews_asp_net_users_reviewer_id");

        // Preserve the status immediately preceding the review.
        // No inverse collection is defined on ReportStatus.
        builder.HasOne(review => review.PreviousStatus)
            .WithMany()
            .HasForeignKey(review => review.PreviousStatusId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_report_reviews_report_statuses_previous_status_id");

        // Preserve the status resulting from the review.
        // This is a separate relationship to ReportStatus.
        builder.HasOne(review => review.NewStatus)
            .WithMany()
            .HasForeignKey(review => review.NewStatusId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_report_reviews_report_statuses_new_status_id");

        // -----------------------------------------------------
        // Unique indexes
        // -----------------------------------------------------

        // Enforce a unique logical review position within each
        // parent report's historical review sequence.
        builder.HasIndex(review => new
            {
                review.ReportId,
                review.ReviewSequence
            })
            .IsUnique()
            .HasDatabaseName(
                "ux_report_reviews_report_sequence");

        // -----------------------------------------------------
        // Standard and composite indexes
        // -----------------------------------------------------

        // Support temporal filtering of a particular report's
        // historical review records.
        builder.HasIndex(review => new
            {
                review.ReportId,
                review.ReviewedAt
            })
            .HasDatabaseName(
                "ix_report_reviews_report_reviewed_at");

        // Support reviewer accountability, activity retrieval,
        // temporal filtering, and reviewer foreign key operations.
        builder.HasIndex(review => new
            {
                review.ReviewerId,
                review.ReviewedAt
            })
            .HasDatabaseName(
                "ix_report_reviews_reviewer_reviewed_at");

        // Support historical previous-status filtering and
        // previous-status foreign key operations.
        builder.HasIndex(review => review.PreviousStatusId)
            .HasDatabaseName(
                "ix_report_reviews_previous_status_id");

        // Support historical resulting-status filtering and
        // resulting-status foreign key operations.
        builder.HasIndex(review => review.NewStatusId)
            .HasDatabaseName(
                "ix_report_reviews_new_status_id");
    }
}
