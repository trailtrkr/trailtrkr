using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the Report entity,
/// including scalar properties, foreign key relationships,
/// spatial mappings, integrity constraints, concurrency
/// protection, and indexes.
///
/// Report represents the common parent entity for wildlife
/// observations and trail condition reports.
///
/// Cross-table business invariants, including subtype
/// exclusivity and review lifecycle consistency, must be
/// enforced through transactional application services.
/// </summary>
public class ReportConfiguration
    : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        // -------------------------------------------------
        // Table mapping and check constraints
        // -------------------------------------------------

        builder.ToTable("reports", table =>
        {
            // Report identifiers must not contain an empty UUID.
            table.HasCheckConstraint(
                "ck_reports_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Submission request identifiers must not be empty.
            table.HasCheckConstraint(
                "ck_reports_submission_request_id_not_empty",
                "submission_request_id <> " +
                "'00000000-0000-0000-0000-000000000000'::uuid");

            // Report locations must contain a nonempty point
            // with valid WGS 84 longitude and latitude values.
            table.HasCheckConstraint(
                "ck_reports_location_valid",
                "NOT ST_IsEmpty(location) " +
                "AND ST_X(location) BETWEEN -180 AND 180 " +
                "AND ST_Y(location) BETWEEN -90 AND 90");

            // Submission and modification timestamps must
            // contain finite PostgreSQL timestamp values.
            table.HasCheckConstraint(
                "ck_reports_timestamps_finite",
                "isfinite(submitted_at) AND isfinite(updated_at)");

            // A report cannot be modified before its original
            // submission timestamp.
            table.HasCheckConstraint(
                "ck_reports_timestamp_order",
                "updated_at >= submitted_at");

            // Only defined ReportVisibility enumeration values
            // are permitted:
            // Private = 0, Community = 1.
            table.HasCheckConstraint(
                "ck_reports_visibility_valid",
                "visibility IN (0, 1)");
        });

        // -------------------------------------------------
        // Primary key
        // -------------------------------------------------

        builder.HasKey(report => report.Id)
            .HasName("pk_reports");

        // -------------------------------------------------
        // Scalar properties
        // -------------------------------------------------

        // Application-managed, permanent report identifier.
        builder.Property(report => report.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Authenticated submitting user. Ownership is retained
        // independently of public anonymity preferences.
        builder.Property(report => report.SubmittedById)
            .HasColumnName("submitted_by_id")
            .HasColumnType("uuid")
            .IsRequired();

        // Classification of the report. Classification changes
        // are prohibited during ordinary report editing.
        builder.Property(report => report.ReportTypeId)
            .HasColumnName("report_type_id")
            .HasColumnType("uuid")
            .IsRequired();

        // Current review status. Changes must be coordinated
        // atomically with historical ReportReview records.
        builder.Property(report => report.ReportStatusId)
            .HasColumnName("report_status_id")
            .HasColumnType("uuid")
            .IsRequired();

        // Optional for wildlife observations but required for
        // trail condition reports through application validation.
        builder.Property(report => report.TrailId)
            .HasColumnName("trail_id")
            .HasColumnType("uuid")
            .IsRequired(false);

        // Independently recorded geographic report location.
        // X represents longitude and Y represents latitude.
        builder.Property(report => report.Location)
            .HasColumnName("location")
            .HasColumnType("geometry(Point,4326)")
            .IsRequired();

        // Original application-managed UTC submission timestamp.
        builder.Property(report => report.SubmittedAt)
            .HasColumnName("submitted_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // Application-managed UTC timestamp representing the
        // most recent meaningful report aggregate modification.
        builder.Property(report => report.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // Intended report audience. The application retains
        // responsibility for authorization and disclosure rules.
        builder.Property(report => report.Visibility)
            .HasColumnName("visibility")
            .HasConversion<int>()
            .HasColumnType("integer")
            .ValueGeneratedNever()
            .IsRequired();

        // Controls community-facing identity disclosure without
        // removing the report's actual submitting user.
        builder.Property(report => report.IsAnonymous)
            .HasColumnName("is_anonymous")
            .HasColumnType("boolean")
            .ValueGeneratedNever()
            .IsRequired();

        // Identifies a logical submission request and supports
        // user-scoped submission retry protection.
        builder.Property(report => report.SubmissionRequestId)
            .HasColumnName("submission_request_id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // -------------------------------------------------
        // Optimistic concurrency
        // -------------------------------------------------

        // Maps an EF Core shadow concurrency property to the
        // PostgreSQL-managed xmin system column.
        //
        // This does not introduce an ordinary persisted column
        // or require an additional CLR entity property.
        builder.Property<uint>("Version")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        // -------------------------------------------------
        // Foreign key relationships
        // -------------------------------------------------

        // Every report must retain its authenticated submitting
        // user. User deletion must not remove submitted reports.
        builder.HasOne(report => report.SubmittedBy)
            .WithMany(user => user.SubmittedReports)
            .HasForeignKey(report => report.SubmittedById)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_reports_asp_net_users_submitted_by_id");

        // Referenced report classifications cannot be deleted.
        builder.HasOne(report => report.ReportType)
            .WithMany(reportType => reportType.Reports)
            .HasForeignKey(report => report.ReportTypeId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_reports_report_types_report_type_id");

        // Referenced report status definitions cannot be deleted.
        builder.HasOne(report => report.ReportStatus)
            .WithMany(reportStatus => reportStatus.Reports)
            .HasForeignKey(report => report.ReportStatusId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_reports_report_statuses_report_status_id");

        // ClientNoAction prevents EF Core from automatically
        // clearing nullable trail associations when a referenced
        // trail is deleted.
        builder.HasOne(report => report.Trail)
            .WithMany()
            .HasForeignKey(report => report.TrailId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.ClientNoAction)
            .HasConstraintName(
                "fk_reports_trails_trail_id");

        // Incoming relationships are configured exclusively
        // within their dependent-entity configurations:
        //
        // WildlifeObservationConfiguration:
        //     Required shared primary key relationship, Cascade.
        //
        // TrailConditionReportConfiguration:
        //     Required shared primary key relationship, Cascade.
        //
        // ReportReviewConfiguration:
        //     Required foreign key relationship, Restrict.

        // -------------------------------------------------
        // Unique indexes
        // -------------------------------------------------

        // Prevents multiple reports from being persisted for
        // the same submitting user and submission request ID.
        builder.HasIndex(report => new
            {
                report.SubmittedById,
                report.SubmissionRequestId
            })
            .IsUnique()
            .HasDatabaseName("ux_reports_submitter_request");

        // -------------------------------------------------
        // Standard indexes
        // -------------------------------------------------

        // Supports personal report history queries.
        builder.HasIndex(report => new
            {
                report.SubmittedById,
                report.SubmittedAt
            })
            .HasDatabaseName("ix_reports_submitter_submitted_at");

        // Supports reviewer queues and status-based filtering.
        builder.HasIndex(report => new
            {
                report.ReportStatusId,
                report.SubmittedAt
            })
            .HasDatabaseName("ix_reports_status_submitted_at");

        // Supports trail-specific report history queries.
        builder.HasIndex(report => new
            {
                report.TrailId,
                report.SubmittedAt
            })
            .HasDatabaseName("ix_reports_trail_submitted_at");

        // Supports classification-based filtering and report
        // type foreign key lookup operations.
        builder.HasIndex(report => report.ReportTypeId)
            .HasDatabaseName("ix_reports_report_type_id");

        // -------------------------------------------------
        // Spatial indexes
        // -------------------------------------------------

        // Supports spatial filtering and geographic viewport
        // queries against stored report locations.
        builder.HasIndex(report => report.Location)
            .HasMethod("gist")
            .HasDatabaseName("ix_reports_location_gist");
    }
}
