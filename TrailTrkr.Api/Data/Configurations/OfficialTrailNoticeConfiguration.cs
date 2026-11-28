using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

public class OfficialTrailNoticeConfiguration
    : IEntityTypeConfiguration<OfficialTrailNotice>
{
    public void Configure(
        EntityTypeBuilder<OfficialTrailNotice> builder)
    {
        // Table and check constraints

        builder.ToTable("official_trail_notices", table =>
        {
            table.HasCheckConstraint(
                "ck_official_trail_notices_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            table.HasCheckConstraint(
                "ck_official_trail_notices_notice_type_valid",
                "notice_type IN (0, 1, 2, 3, 4)");

            table.HasCheckConstraint(
                "ck_official_trail_notices_title_not_blank",
                "length(btrim(title)) > 0");

            table.HasCheckConstraint(
                "ck_official_trail_notices_description_not_blank",
                "length(btrim(description)) > 0");

            table.HasCheckConstraint(
                "ck_official_trail_notices_timestamps_finite",
                "isfinite(effective_from) AND " +
                "(effective_until IS NULL OR isfinite(effective_until)) AND " +
                "isfinite(published_at) AND " +
                "isfinite(updated_at) AND " +
                "(withdrawn_at IS NULL OR isfinite(withdrawn_at))");

            table.HasCheckConstraint(
                "ck_official_trail_notices_effective_interval",
                "effective_until IS NULL OR " +
                "effective_until > effective_from");

            table.HasCheckConstraint(
                "ck_official_trail_notices_timestamp_order",
                "updated_at >= published_at");

            table.HasCheckConstraint(
                "ck_official_trail_notices_withdrawal_order",
                "withdrawn_at IS NULL OR " +
                "(withdrawn_at >= published_at AND " +
                "withdrawn_at <= updated_at)");
        });

        // Primary key

        builder.HasKey(notice => notice.Id)
            .HasName("pk_official_trail_notices");

        // Scalar attribute mappings

        builder.Property(notice => notice.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(notice => notice.TrailId)
            .HasColumnName("trail_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(notice => notice.PublishedById)
            .HasColumnName("published_by_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(notice => notice.NoticeType)
            .HasColumnName("notice_type")
            .HasColumnType("integer")
            .HasConversion<int>()
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(notice => notice.Title)
            .HasColumnName("title")
            .HasColumnType("character varying(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(notice => notice.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(notice => notice.EffectiveFrom)
            .HasColumnName("effective_from")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(notice => notice.EffectiveUntil)
            .HasColumnName("effective_until")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired(false);

        builder.Property(notice => notice.PublishedAt)
            .HasColumnName("published_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(notice => notice.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(notice => notice.WithdrawnAt)
            .HasColumnName("withdrawn_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired(false);

        // Optimistic concurrency

        builder.Property<uint>("Version")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        // Foreign key relationships

        builder.HasOne(notice => notice.Trail)
            .WithMany(trail => trail.OfficialNotices)
            .HasForeignKey(notice => notice.TrailId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_official_trail_notices_trails_trail_id");

        builder.HasOne(notice => notice.PublishedBy)
            .WithMany(user => user.PublishedNotices)
            .HasForeignKey(notice => notice.PublishedById)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_official_trail_notices_asp_net_users_published_by_id");

        // Standard and composite indexes

        builder.HasIndex(notice => new
            {
                notice.TrailId,
                notice.EffectiveFrom
            })
            .HasDatabaseName(
                "ix_official_trail_notices_trail_effective_from");

        builder.HasIndex(notice => notice.PublishedById)
            .HasDatabaseName(
                "ix_official_trail_notices_published_by_id");
    }
}
