using TrailTrkr.Api.Data.Enums;
using TrailTrkr.Api.Identity;

namespace TrailTrkr.Api.Data.Entities;

public class OfficialTrailNotice
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TrailId { get; set; }

    public Guid PublishedById { get; set; }

    public OfficialNoticeType NoticeType { get; set; }
        = OfficialNoticeType.GeneralAnnouncement;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime EffectiveFrom { get; set; }

    public DateTime? EffectiveUntil { get; set; }

    public DateTime PublishedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? WithdrawnAt { get; set; }

    public Trail Trail { get; set; } = null!;

    public ApplicationUser PublishedBy { get; set; } = null!;
}
