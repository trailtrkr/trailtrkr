namespace TrailTrkr.Api.Data.Entities;

public class TrailSafetyAssessment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TrailId { get; set; }

    public decimal Score { get; set; }

    public string AlgorithmVersion { get; set; } = string.Empty;

    public DateTime AssessedAt { get; set; }

    public Trail Trail { get; set; } = null!;

    public ICollection<TrailSafetyAssessmentFactor> AssessmentFactors
        { get; set; } = new List<TrailSafetyAssessmentFactor>();
}
