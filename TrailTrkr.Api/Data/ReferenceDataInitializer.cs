using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TrailTrkr.Api.Data.Entities;

namespace TrailTrkr.Api.Data;

/// <summary>
/// Initializes the essential TrailTrkr domain reference data
/// while preserving existing classification records.
/// </summary>
public sealed class ReferenceDataInitializer
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ReferenceDataInitializer> _logger;

    public ReferenceDataInitializer(
        ApplicationDbContext context,
        ILogger<ReferenceDataInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Defines a reference record with a permanent identifier
    /// and stable application-level classification code.
    /// </summary>
    private sealed record ReferenceSeed(
        Guid Id,
        string Code,
        string Name,
        string Description);

    // ---------------------------------------------------------
    // Report type reference data
    // ---------------------------------------------------------

    private static readonly ReferenceSeed[] ReportTypeSeeds =
    {
        new(
            Guid.Parse("10000000-0000-4000-8000-000000000001"),
            "WILDLIFE_OBSERVATION",
            "Wildlife Observation",
            "A reported observation of wildlife."),

        new(
            Guid.Parse("10000000-0000-4000-8000-000000000002"),
            "TRAIL_CONDITION",
            "Trail Condition",
            "A reported trail condition or safety concern.")
    };

    // ---------------------------------------------------------
    // Report status reference data
    // ---------------------------------------------------------

    private static readonly ReferenceSeed[] ReportStatusSeeds =
    {
        new(
            Guid.Parse("20000000-0000-4000-8000-000000000001"),
            "UNREVIEWED",
            "Unreviewed",
            "Submitted but not yet reviewed."),

        new(
            Guid.Parse("20000000-0000-4000-8000-000000000002"),
            "VERIFIED",
            "Verified",
            "Reviewed and accepted as valid."),

        new(
            Guid.Parse("20000000-0000-4000-8000-000000000003"),
            "REJECTED",
            "Rejected",
            "Reviewed and determined to be invalid or unsuitable."),

        new(
            Guid.Parse("20000000-0000-4000-8000-000000000004"),
            "NEEDS_INFORMATION",
            "Needs Information",
            "Additional information is required before verification.")
    };

    // ---------------------------------------------------------
    // Trail condition type reference data
    // ---------------------------------------------------------

    private static readonly ReferenceSeed[] ConditionTypeSeeds =
    {
        new(
            Guid.Parse("30000000-0000-4000-8000-000000000001"),
            "OBSTRUCTION",
            "Trail Obstruction",
            "An obstruction that restricts normal trail passage."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000002"),
            "FLOODING",
            "Flooding",
            "Standing or flowing water affecting trail accessibility."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000003"),
            "MUD",
            "Muddy Conditions",
            "Muddy or excessively saturated trail surfaces."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000004"),
            "ICE_SNOW",
            "Ice or Snow",
            "Ice or snow affecting trail accessibility or safety."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000005"),
            "EROSION",
            "Trail Erosion",
            "Erosion affecting trail stability or usability."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000006"),
            "SURFACE_DAMAGE",
            "Trail Surface Damage",
            "Damage or deterioration of the trail surface."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000007"),
            "INFRASTRUCTURE_DAMAGE",
            "Infrastructure Damage",
            "Damage to trail infrastructure or associated facilities."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000008"),
            "DANGEROUS_WILDLIFE",
            "Dangerous Wildlife",
            "Wildlife presenting a potential safety concern."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000009"),
            "OTHER_HAZARD",
            "Other Safety Hazard",
            "A safety concern not covered by another classification."),

        new(
            Guid.Parse("30000000-0000-4000-8000-000000000010"),
            "GOOD_CONDITION",
            "Good Trail Condition",
            "A favorable trail condition without an identified hazard.")
    };

    // ---------------------------------------------------------
    // Controlled reference data initialization
    // ---------------------------------------------------------

    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Beginning domain reference data initialization.");

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        var reportTypesAdded =
            await InitializeReportTypesAsync(cancellationToken);

        var reportStatusesAdded =
            await InitializeReportStatusesAsync(cancellationToken);

        var conditionTypesAdded =
            await InitializeConditionTypesAsync(cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Domain reference data initialization completed. " +
            "Report types added: {ReportTypes}. " +
            "Report statuses added: {ReportStatuses}. " +
            "Condition types added: {ConditionTypes}.",
            reportTypesAdded,
            reportStatusesAdded,
            conditionTypesAdded);
    }

    // ---------------------------------------------------------
    // Report type initialization
    // ---------------------------------------------------------

    private async Task<int> InitializeReportTypesAsync(
        CancellationToken cancellationToken)
    {
        var existing = await _context.ReportTypes
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var added = 0;

        foreach (var seed in ReportTypeSeeds)
        {
            if (!ShouldInsert(
                seed,
                existing.Select(x => (x.Id, x.Code)),
                "report_types"))
            {
                continue;
            }

            _context.ReportTypes.Add(new ReportType
            {
                Id = seed.Id,
                Code = seed.Code,
                Name = seed.Name,
                Description = seed.Description
            });

            added++;
        }

        return added;
    }

    // ---------------------------------------------------------
    // Report status initialization
    // ---------------------------------------------------------

    private async Task<int> InitializeReportStatusesAsync(
        CancellationToken cancellationToken)
    {
        var existing = await _context.ReportStatuses
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var added = 0;

        foreach (var seed in ReportStatusSeeds)
        {
            if (!ShouldInsert(
                seed,
                existing.Select(x => (x.Id, x.Code)),
                "report_statuses"))
            {
                continue;
            }

            _context.ReportStatuses.Add(new ReportStatus
            {
                Id = seed.Id,
                Code = seed.Code,
                Name = seed.Name,
                Description = seed.Description
            });

            added++;
        }

        return added;
    }

    // ---------------------------------------------------------
    // Condition type initialization
    // ---------------------------------------------------------

    private async Task<int> InitializeConditionTypesAsync(
        CancellationToken cancellationToken)
    {
        var existing = await _context.ConditionTypes
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var added = 0;

        foreach (var seed in ConditionTypeSeeds)
        {
            if (!ShouldInsert(
                seed,
                existing.Select(x => (x.Id, x.Code)),
                "condition_types"))
            {
                continue;
            }

            _context.ConditionTypes.Add(new ConditionType
            {
                Id = seed.Id,
                Code = seed.Code,
                Name = seed.Name,
                Description = seed.Description
            });

            added++;
        }

        return added;
    }

    // ---------------------------------------------------------
    // Existing record and identifier conflict handling
    // ---------------------------------------------------------

    private bool ShouldInsert(
        ReferenceSeed seed,
        IEnumerable<(Guid Id, string Code)> existing,
        string tableName)
    {
        foreach (var record in existing)
        {
            var sameId = record.Id == seed.Id;

            var sameCode = string.Equals(
                record.Code,
                seed.Code,
                StringComparison.Ordinal);

            if (sameId && sameCode)
            {
                _logger.LogDebug(
                    "Reference record {Code} already exists in {Table}.",
                    seed.Code,
                    tableName);

                return false;
            }

            if (sameId || sameCode)
            {
                throw new InvalidOperationException(
                    $"Reference data conflict in {tableName} " +
                    $"for classification '{seed.Code}'. " +
                    "Existing records have been preserved.");
            }
        }

        return true;
    }
}
