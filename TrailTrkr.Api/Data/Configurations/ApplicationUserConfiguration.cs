using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Identity;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the Trailtrkr-specific relational configuration for
/// the ApplicationUser entity while preserving the standard
/// ASP.NET Core Identity relational architecture.
/// </summary>
public class ApplicationUserConfiguration
    : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(
        EntityTypeBuilder<ApplicationUser> builder)
    {
        // -----------------------------------------------------
        // Table mapping and check constraints
        // -----------------------------------------------------

        // Preserve the standard ASP.NET Core Identity table name.
        builder.ToTable("AspNetUsers", table =>
        {
            // Display names must contain non-space characters.
            table.HasCheckConstraint(
                "ck_asp_net_users_display_name_not_blank",
                "length(btrim(\"DisplayName\")) > 0");

            // Account creation timestamps must be finite.
            table.HasCheckConstraint(
                "ck_asp_net_users_created_at_finite",
                "isfinite(\"CreatedAt\")");

            // Account usernames must not be empty or space-only.
            table.HasCheckConstraint(
                "ck_asp_net_users_username_not_blank",
                "length(btrim(\"UserName\")) > 0");

            // Normalized usernames must not be empty or space-only.
            table.HasCheckConstraint(
                "ck_asp_net_users_normalized_username_not_blank",
                "length(btrim(\"NormalizedUserName\")) > 0");

            // Account email addresses must not be empty or space-only.
            table.HasCheckConstraint(
                "ck_asp_net_users_email_not_blank",
                "length(btrim(\"Email\")) > 0");

            // Normalized email addresses must not be empty or space-only.
            table.HasCheckConstraint(
                "ck_asp_net_users_normalized_email_not_blank",
                "length(btrim(\"NormalizedEmail\")) > 0");
        });

        // -----------------------------------------------------
        // Primary key
        // -----------------------------------------------------

        // Preserve the standard Identity GUID primary key and
        // framework/provider-managed key generation behavior.

        // -----------------------------------------------------
        // Custom scalar properties
        // -----------------------------------------------------

        // User-facing display name, independent of the user's
        // authentication identifiers. Duplicate names are permitted.
        builder.Property(user => user.DisplayName)
            .HasColumnName("DisplayName")
            .HasMaxLength(100)
            .HasColumnType("character varying(100)")
            .ValueGeneratedNever()
            .IsRequired();

        // Original account creation timestamp, supplied by the
        // application in UTC and preserved after account creation.
        builder.Property(user => user.CreatedAt)
            .HasColumnName("CreatedAt")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // -----------------------------------------------------
        // Inherited account identifier properties
        // -----------------------------------------------------

        // Trailtrkr uses the account email address as the
        // authentication username.
        builder.Property(user => user.UserName)
            .HasColumnName("UserName")
            .HasMaxLength(256)
            .HasColumnType("character varying(256)")
            .IsRequired();

        // Username normalization remains managed by Identity.
        builder.Property(user => user.NormalizedUserName)
            .HasColumnName("NormalizedUserName")
            .HasMaxLength(256)
            .HasColumnType("character varying(256)")
            .IsRequired();

        // Every Trailtrkr account requires an email address.
        builder.Property(user => user.Email)
            .HasColumnName("Email")
            .HasMaxLength(256)
            .HasColumnType("character varying(256)")
            .IsRequired();

        // Email normalization remains managed by Identity.
        builder.Property(user => user.NormalizedEmail)
            .HasColumnName("NormalizedEmail")
            .HasMaxLength(256)
            .HasColumnType("character varying(256)")
            .IsRequired();

        // -----------------------------------------------------
        // Foreign key relationships
        // -----------------------------------------------------

        // Internal Identity relationships remain configured by
        // the base IdentityDbContext model.

        // Domain relationships are configured exclusively within
        // their respective dependent entity configuration classes:
        //
        // - ReportConfiguration
        // - ReportReviewConfiguration
        // - OfficialTrailNoticeConfiguration

        // -----------------------------------------------------
        // Unique indexes
        // -----------------------------------------------------

        // Strengthen the existing Identity email index to enforce
        // normalized email uniqueness at the database level.
        builder.HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("EmailIndex");

        // Preserve the existing framework-managed unique
        // normalized username index (UserNameIndex).

        // -----------------------------------------------------
        // Standard and composite indexes
        // -----------------------------------------------------

        // No additional indexes are currently required.
        // Preserve all remaining framework-managed indexes.
    }
}