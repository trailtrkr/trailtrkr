using Microsoft.AspNetCore.Identity;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Identity;

/// <summary>
/// Represents a Trailtrkr user account and extends
/// the standard ASP.NET Core Identity user model.
/// Authentication information and authorization role
/// associations are maintained by the Identity framework.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    // Trailtrkr profile information

    /// <summary>
    /// Human-readable name used for application profile
    /// and user-facing interactions, subject to applicable
    /// privacy and anonymity requirements.
    /// Independent of the account's authentication identifier.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    // Account metadata

    /// <summary>
    /// Date and time at which the user account was created,
    /// expressed in UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    // Navigation properties

    /// <summary>
    /// Reports originally submitted by this user.
    /// The submitting account remains associated with
    /// the report independently of its public anonymity
    /// or visibility settings.
    /// </summary>
    public ICollection<Report> SubmittedReports
        { get; set; } = new List<Report>();

    /// <summary>
    /// Historical report reviews performed by this user.
    /// Preserves the relationship between a review
    /// decision and the account responsible for it.
    /// </summary>
    public ICollection<ReportReview> ConductedReviews
        { get; set; } = new List<ReportReview>();

    /// <summary>
    /// Official trail notices originally published
    /// by this user.
    /// Preserves the original publishing account
    /// independently of subsequent notice modifications.
    /// </summary>
    public ICollection<OfficialTrailNotice> PublishedNotices
        { get; set; } = new List<OfficialTrailNotice>();
}