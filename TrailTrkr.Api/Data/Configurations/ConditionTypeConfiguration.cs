using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

/// <summary>
/// Defines the relational configuration for the ConditionType entity.
/// </summary>
/// <remarks>
/// ConditionType provides a standardized reference catalog for classifying
/// user-submitted trail condition reports. Each classification maintains a
/// stable identifier and unique programmatic code, while its display name
/// and optional description provide human-readable classification details.
///
/// This configuration establishes the table mapping, primary key, scalar
/// property mappings, check constraints, and unique classification code
/// index. The incoming relationship from TrailConditionReport is configured
/// within the dependent entity's configuration class.
/// </remarks>
public class ConditionTypeConfiguration
    : IEntityTypeConfiguration<ConditionType>
{
    /// <summary>
    /// Configures the relational mapping and integrity requirements
    /// for the ConditionType entity.
    /// </summary>
    /// <param name="builder">
    /// The entity type builder used to configure ConditionType.
    /// </param>
    public void Configure(EntityTypeBuilder<ConditionType> builder)
    {
        // ------------------------------------------------------------
        // Table mapping and check constraints
        // ------------------------------------------------------------

        builder.ToTable("condition_types", table =>
        {
            // Prevent an empty UUID from being used as a classification
            // identifier.
            table.HasCheckConstraint(
                "ck_condition_types_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            // Require a nonempty classification code containing at least
            // one character other than an ordinary space.
            table.HasCheckConstraint(
                "ck_condition_types_code_not_blank",
                "length(btrim(code)) > 0");

            // Enforce the standardized uppercase ASCII classification
            // code format. The C collation provides predictable
            // character-range semantics for the regular expression.
            table.HasCheckConstraint(
                "ck_condition_types_code_format",
                "code COLLATE \"C\" ~ '^[A-Z][A-Z0-9_]*$'");

            // Require a nonempty human-readable classification name.
            table.HasCheckConstraint(
                "ck_condition_types_name_not_blank",
                "length(btrim(name)) > 0");
        });

        // ------------------------------------------------------------
        // Primary key
        // ------------------------------------------------------------

        builder.HasKey(conditionType => conditionType.Id)
            .HasName("pk_condition_types");

        // ------------------------------------------------------------
        // Scalar property mappings
        // ------------------------------------------------------------

        // Application-assigned UUID identifying the classification.
        // Seeded classifications will receive stable, explicit UUIDs.
        builder.Property(conditionType => conditionType.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        // Stable programmatic classification code.
        // Code uniqueness is enforced through a secondary unique index.
        builder.Property(conditionType => conditionType.Code)
            .HasColumnName("code")
            .HasMaxLength(50)
            .HasColumnType("character varying(50)")
            .IsRequired();

        // Human-readable classification name.
        // Names are not required to be unique.
        builder.Property(conditionType => conditionType.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .HasColumnType("character varying(100)")
            .IsRequired();

        // Optional reusable definition of the classification.
        // Individual encounter descriptions belong to TrailConditionReport.
        builder.Property(conditionType => conditionType.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired(false);

        // ------------------------------------------------------------
        // Unique indexes
        // ------------------------------------------------------------

        // Enforce unique classification codes and support efficient
        // classification resolution by stable programmatic code.
        builder.HasIndex(conditionType => conditionType.Code)
            .IsUnique()
            .HasDatabaseName("ux_condition_types_code");

        // The incoming TrailConditionReport relationship is configured
        // within TrailConditionReportConfiguration using a required
        // foreign key and Restrict deletion behavior.
        //
        // Reference data seeding is configured separately to preserve
        // stable classification identifiers across environments.
    }
}
