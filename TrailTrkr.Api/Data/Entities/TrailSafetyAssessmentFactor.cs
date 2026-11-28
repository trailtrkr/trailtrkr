namespace TrailTrkr.Api.Data.Entities;

/// <summary>
/// Represents an individual safety factor evaluated
/// during a specific trail safety assessment.
/// Preserves the factor value, applied weight, and
/// historical contribution produced by the applicable
/// assessment algorithm.
/// </summary>
public class TrailSafetyAssessmentFactor
{
    // Composite primary key and foreign keys
    public Guid AssessmentId { get; set; }

    public Guid SafetyFactorId { get; set; }

    // Assessment-specific factor information

    /// <summary>
    /// Value assigned to the safety factor during
    /// this specific historical assessment.
    /// </summary>
    public decimal FactorValue { get; set; }

    /// <summary>
    /// Actual weight applied to the safety factor
    /// during this assessment, independent of subsequent
    /// changes to the factor's default weight.
    /// </summary>
    public decimal WeightUsed { get; set; }

    /// <summary>
    /// Historical contribution produced by the applicable
    /// assessment algorithm for this safety factor.
    /// May incorporate algorithm-specific transformations
    /// or adjustments beyond the factor value and weight.
    /// Must remain consistent with the original
    /// assessment calculation.
    /// </summary>
    public decimal Contribution { get; set; }

    // Navigation properties
    public TrailSafetyAssessment Assessment { get; set; }
        = null!;

    public SafetyFactor SafetyFactor { get; set; }
        = null!;
}