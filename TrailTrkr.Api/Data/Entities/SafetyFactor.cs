namespace TrailTrkr.Api.Data.Entities;

public class SafetyFactor
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal DefaultWeight { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<TrailSafetyAssessmentFactor> AssessmentFactors
        { get; set; } = new List<TrailSafetyAssessmentFactor>();
}
