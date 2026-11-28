using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data.Configurations;

public class TrailSafetyAssessmentFactorConfiguration
    : IEntityTypeConfiguration<TrailSafetyAssessmentFactor>
{
    public void Configure(
        EntityTypeBuilder<TrailSafetyAssessmentFactor> builder)
    {
        // Table and check constraints
        builder.ToTable("trail_safety_assessment_factors", table =>
        {
            table.HasCheckConstraint(
                "ck_trail_safety_assessment_factors_factor_value_valid",
                "factor_value <> 'NaN'::numeric " +
                "AND factor_value BETWEEN 0 AND 1");

            table.HasCheckConstraint(
                "ck_trail_safety_assessment_factors_weight_used_valid",
                "weight_used <> 'NaN'::numeric " +
                "AND weight_used BETWEEN 0 AND 1");

            table.HasCheckConstraint(
                "ck_trail_safety_assessment_factors_contribution_valid",
                "contribution <> 'NaN'::numeric " +
                "AND contribution BETWEEN 0 AND 1");
        });

        // Composite primary key
        builder.HasKey(assessmentFactor => new
        {
            assessmentFactor.AssessmentId,
            assessmentFactor.SafetyFactorId
        })
        .HasName("pk_trail_safety_assessment_factors");

        // Scalar attributes
        builder.Property(assessmentFactor => assessmentFactor.AssessmentId)
            .HasColumnName("assessment_id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(assessmentFactor => assessmentFactor.SafetyFactorId)
            .HasColumnName("safety_factor_id")
            .HasColumnType("uuid")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(assessmentFactor => assessmentFactor.FactorValue)
            .HasColumnName("factor_value")
            .HasColumnType("numeric(12,6)")
            .HasPrecision(12, 6)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(assessmentFactor => assessmentFactor.WeightUsed)
            .HasColumnName("weight_used")
            .HasColumnType("numeric(12,6)")
            .HasPrecision(12, 6)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(assessmentFactor => assessmentFactor.Contribution)
            .HasColumnName("contribution")
            .HasColumnType("numeric(12,6)")
            .HasPrecision(12, 6)
            .ValueGeneratedNever()
            .IsRequired();

        // Foreign key relationships
        builder.HasOne(assessmentFactor => assessmentFactor.Assessment)
            .WithMany(assessment => assessment.AssessmentFactors)
            .HasForeignKey(assessmentFactor => assessmentFactor.AssessmentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName(
                "fk_trail_safety_assessment_factors_assessments_assessment_id");

        builder.HasOne(assessmentFactor => assessmentFactor.SafetyFactor)
            .WithMany(safetyFactor => safetyFactor.AssessmentFactors)
            .HasForeignKey(assessmentFactor => assessmentFactor.SafetyFactorId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_trail_safety_assessment_factors_safety_factors_factor_id");

        // Standard indexes
        builder.HasIndex(assessmentFactor => assessmentFactor.SafetyFactorId)
            .HasDatabaseName(
                "ix_trail_safety_assessment_factors_safety_factor_id");
    }
}
