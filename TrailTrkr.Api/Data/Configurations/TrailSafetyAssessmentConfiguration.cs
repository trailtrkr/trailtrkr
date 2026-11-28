using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

public class TrailSafetyAssessmentConfiguration
    : IEntityTypeConfiguration<TrailSafetyAssessment>
{
    public void Configure(
        EntityTypeBuilder<TrailSafetyAssessment> builder)
    {
        // Table and check constraints
        builder.ToTable("trail_safety_assessments", table =>
        {
            table.HasCheckConstraint(
                "ck_trail_safety_assessments_id_not_empty",
                "id <> '00000000-0000-0000-0000-000000000000'::uuid");

            table.HasCheckConstraint(
                "ck_trail_safety_assessments_score_valid",
                "score <> 'NaN'::numeric AND score BETWEEN 0 AND 1");

            table.HasCheckConstraint(
                "ck_trail_safety_assessments_algorithm_version_not_blank",
                "length(btrim(algorithm_version)) > 0");

            table.HasCheckConstraint(
                "ck_trail_safety_assessments_assessed_at_finite",
                "isfinite(assessed_at)");
        });

        // Primary key
        builder.HasKey(assessment => assessment.Id)
            .HasName("pk_trail_safety_assessments");

        // Scalar attributes
        builder.Property(assessment => assessment.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(assessment => assessment.TrailId)
            .HasColumnName("trail_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(assessment => assessment.Score)
            .HasColumnName("score")
            .HasColumnType("numeric(12,6)")
            .HasPrecision(12, 6)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(assessment => assessment.AlgorithmVersion)
            .HasColumnName("algorithm_version")
            .HasColumnType("character varying(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(assessment => assessment.AssessedAt)
            .HasColumnName("assessed_at")
            .HasColumnType("timestamp with time zone")
            .ValueGeneratedNever()
            .IsRequired();

        // Foreign key relationships
        builder.HasOne(assessment => assessment.Trail)
            .WithMany(trail => trail.SafetyAssessments)
            .HasForeignKey(assessment => assessment.TrailId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_trail_safety_assessments_trails_trail_id");

        // Standard and composite indexes
        builder.HasIndex(assessment => new
        {
            assessment.TrailId,
            assessment.AssessedAt,
            assessment.Id
        })
        .HasDatabaseName(
            "ix_trail_safety_assessments_trail_assessed_at");
    }
}
