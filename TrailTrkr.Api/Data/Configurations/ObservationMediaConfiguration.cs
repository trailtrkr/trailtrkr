using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the ObservationMedia entity.
/// Observation media records store metadata associated with photographic
/// evidence maintained in Google Cloud Storage.
/// </summary>
/// <remarks>
/// Each media record belongs to exactly one wildlife observation and
/// references a uniquely identified object in the configured storage bucket.
///
/// Relational cascade deletion removes media metadata but does not delete
/// the corresponding cloud storage objects. External storage operations,
/// authorization, and lifecycle coordination are managed by application
/// services.
///
/// Meaningful media modifications participate in the parent Report's
/// optimistic concurrency strategy.
/// </remarks>
public class ObservationMediaConfiguration
    : IEntityTypeConfiguration<ObservationMedia>
{
    public void Configure(EntityTypeBuilder<ObservationMedia> builder)
    {
        // -------------------------------------------------------------
        // Table mapping and check constraints
        // -------------------------------------------------------------

        builder.ToTable("observation_media", table =>
        {
            // Prevent empty application-generated media identifiers.
            table.HasCheckConstraint(
                "ck_observation_media_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Require a nonblank cloud storage object key.
            table.HasCheckConstraint(
                "ck_observation_media_object_key_not_blank",
                "length(btrim(object_key)) > 0");

            // Enforce the Google Cloud Storage flat-namespace object
            // name limit of 1,024 bytes, assuming UTF-8 encoding.
            table.HasCheckConstraint(
                "ck_observation_media_object_key_byte_length",
                "octet_length(object_key) <= 1024");

            // Require a nonblank media content type.
            table.HasCheckConstraint(
                "ck_observation_media_content_type_not_blank",
                "length(btrim(content_type)) > 0");

            // Require a strictly positive stored object size.
            table.HasCheckConstraint(
                "ck_observation_media_file_size_positive",
                "file_size_bytes > 0");

            // Reject PostgreSQL infinite timestamp values.
            table.HasCheckConstraint(
                "ck_observation_media_uploaded_at_finite",
                "isfinite(uploaded_at)");
        });

        // -------------------------------------------------------------
        // Primary key
        // -------------------------------------------------------------

        builder.HasKey(media => media.Id)
            .HasName("pk_observation_media");

        // -------------------------------------------------------------
        // Scalar properties
        // -------------------------------------------------------------

        // Application-generated, immutable media identifier.
        builder.Property(media => media.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Required reference to WildlifeObservation.ReportId.
        builder.Property(media => media.ObservationId)
            .HasColumnName("observation_id")
            .HasColumnType("uuid")
            .IsRequired();

        // Unique, application-generated cloud storage object key.
        // Object keys are preserved exactly and are not normalized.
        builder.Property(media => media.ObjectKey)
            .HasColumnName("object_key")
            .HasMaxLength(1024)
            .HasColumnType("character varying(1024)")
            .IsRequired();

        // Optional descriptive filename supplied with the original upload.
        // This value is not used to identify the cloud storage object.
        builder.Property(media => media.OriginalFileName)
            .HasColumnName("original_file_name")
            .HasMaxLength(255)
            .HasColumnType("character varying(255)")
            .IsRequired(false);

        // Validated content type of the stored media object.
        builder.Property(media => media.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(255)
            .HasColumnType("character varying(255)")
            .IsRequired();

        // Actual size of the stored cloud object, measured in bytes.
        builder.Property(media => media.FileSizeBytes)
            .HasColumnName("file_size_bytes")
            .HasColumnType("bigint")
            .IsRequired();

        // Server-controlled UTC timestamp representing successful
        // completion and confirmation of the media upload.
        builder.Property(media => media.UploadedAt)
            .HasColumnName("uploaded_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // -------------------------------------------------------------
        // Aggregate concurrency
        // -------------------------------------------------------------

        // ObservationMedia does not define an independent concurrency
        // token. Meaningful media changes must participate in the
        // parent Report's xmin-based optimistic concurrency strategy.
        //
        // Application services must perform a concurrency-checked
        // parent Report update within the same database transaction.

        // -------------------------------------------------------------
        // Foreign key relationships
        // -------------------------------------------------------------

        // Each media record belongs to exactly one wildlife observation.
        // ObservationId references the shared ReportId primary key of
        // WildlifeObservation.
        //
        // Cascade deletion removes dependent media metadata only.
        // Cloud storage object cleanup is managed separately.
        builder.HasOne(media => media.WildlifeObservation)
            .WithMany(observation => observation.Media)
            .HasForeignKey(media => media.ObservationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName(
                "fk_observation_media_wildlife_observations_observation_id");

        // -------------------------------------------------------------
        // Unique indexes
        // -------------------------------------------------------------

        // Prevent multiple media records from referencing the same
        // object key within the configured media storage bucket.
        builder.HasIndex(media => media.ObjectKey)
            .IsUnique()
            .HasDatabaseName("ux_observation_media_object_key");

        // -------------------------------------------------------------
        // Standard indexes
        // -------------------------------------------------------------

        // Support observation-specific media retrieval, relationship
        // joins, and efficient dependent record deletion.
        builder.HasIndex(media => media.ObservationId)
            .HasDatabaseName("ix_observation_media_observation_id");
    }
}
