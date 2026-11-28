using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

public class SafetyFactorConfiguration
    : IEntityTypeConfiguration<SafetyFactor>
{
    public void Configure(EntityTypeBuilder<SafetyFactor> builder)
    {
        // Table and check constraints
        builder.ToTable("safety_factors", table =>
        {
            table.HasCheckConstraint(
                "ck_safety_factors_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            table.HasCheckConstraint(
                "ck_safety_factors_code_not_blank",
                "length(btrim(code)) > 0");

            table.HasCheckConstraint(
                "ck_safety_factors_code_format",
                "code COLLATE \"C\" ~ '^[A-Z][A-Z0-9_]*$'");

            table.HasCheckConstraint(
                "ck_safety_factors_name_not_blank",
                "length(btrim(name)) > 0");

            table.HasCheckConstraint(
                "ck_safety_factors_timestamps_finite",
                "isfinite(created_at) AND isfinite(updated_at)");

            table.HasCheckConstraint(
                "ck_safety_factors_timestamp_order",
                "updated_at >= created_at");

            table.HasCheckConstraint(
                "ck_safety_factors_default_weight_valid",
                "default_weight <> 'NaN'::numeric " +
                "AND default_weight BETWEEN 0 AND 1");
        });

        // Primary key
        builder.HasKey(safetyFactor => safetyFactor.Id)
            .HasName("pk_safety_factors");

        // Scalar attributes
        builder.Property(safetyFactor => safetyFactor.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(safetyFactor => safetyFactor.Code)
            .HasColumnName("code")
            .HasColumnType("character varying(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(safetyFactor => safetyFactor.Name)
            .HasColumnName("name")
            .HasColumnType("character varying(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(safetyFactor => safetyFactor.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired(false);

        builder.Property(safetyFactor => safetyFactor.DefaultWeight)
            .HasColumnName("default_weight")
            .HasColumnType("numeric(12,6)")
            .HasPrecision(12, 6)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(safetyFactor => safetyFactor.IsEnabled)
            .HasColumnName("is_enabled")
            .HasColumnType("boolean")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(safetyFactor => safetyFactor.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(safetyFactor => safetyFactor.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // Optimistic concurrency
        builder.Property<uint>("Version")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        // Unique indexes
        builder.HasIndex(safetyFactor => safetyFactor.Code)
            .IsUnique()
            .HasDatabaseName("ux_safety_factors_code");
    }
}
