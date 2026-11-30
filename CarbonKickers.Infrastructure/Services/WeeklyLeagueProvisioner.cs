using CarbonKickers.Application.Leagues;
using CarbonKickers.Domain.Entities;
using CarbonKickers.Infrastructure.Data;
using CarbonKickers.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CarbonKickers.Infrastructure.Services;

public sealed class WeeklyLeagueProvisioner : IWeeklyLeagueProvisioner
{
    private readonly AppDbContext _db;
    private readonly ILogger<WeeklyLeagueProvisioner>? _logger;

    public WeeklyLeagueProvisioner(
        AppDbContext db,
        ILogger<WeeklyLeagueProvisioner>? logger = null
    )
    {
        _db = db;
        _logger = logger;
    }

    public async Task<CreateWeeklyLeaguesResponse> EnsureCurrentWeekLeaguesAsync(
        bool throwOnInvalidRules = false,
        CancellationToken cancellationToken = default
    )
    {
        var now = DateTime.UtcNow;
        var daysSinceMonday = ((int)now.DayOfWeek + 6) % 7;

        var weekStartUtc = now.Date.AddDays(-daysSinceMonday);
        var weekEndUtc = weekStartUtc.AddDays(7);

        var definitions = await _db
            .LeagueTierRules.AsNoTracking()
            .Where(rule => rule.IsActive)
            .OrderBy(rule => rule.MinXp)
            .ToListAsync(cancellationToken);

        var validationError = ValidateLeagueTierRules(definitions);

        if (validationError is not null)
        {
            if (throwOnInvalidRules)
            {
                throw new InvalidOperationException(validationError);
            }

            if (definitions.Count > 0)
            {
                _logger?.LogWarning(
                    "Skipping automatic weekly league creation due to invalid tier rules: {Reason}",
                    validationError
                );
            }

            return new CreateWeeklyLeaguesResponse(weekStartUtc, weekEndUtc, []);
        }

        var existingTierNames = await _db
            .Leagues.AsNoTracking()
            .Where(league => league.StartDate == weekStartUtc && league.EndDate == weekEndUtc)
            .Select(league => league.TierName)
            .ToHashSetAsync(cancellationToken);

        var addedLeagues = new List<League>();

        foreach (var definition in definitions)
        {
            if (existingTierNames.Contains(definition.TierName))
            {
                continue;
            }

            var league = new League
            {
                TierName = definition.TierName,
                MinXp = definition.MinXp,
                MaxXp = definition.MaxXp ?? int.MaxValue,
                StartDate = weekStartUtc,
                EndDate = weekEndUtc,
            };

            _db.Leagues.Add(league);
            addedLeagues.Add(league);
        }

        if (addedLeagues.Count > 0)
        {
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Another request or worker created this week's leagues concurrently.
                foreach (var added in addedLeagues)
                {
                    _db.Entry(added).State = EntityState.Detached;
                }
            }
        }

        var leagues = await _db
            .Leagues.AsNoTracking()
            .Where(league => league.StartDate == weekStartUtc && league.EndDate == weekEndUtc)
            .OrderBy(league => league.MinXp)
            .Select(league => new LeagueAdminResponse(
                league.Id,
                league.TierName,
                league.MinXp,
                league.MaxXp,
                league.StartDate,
                league.EndDate
            ))
            .ToListAsync(cancellationToken);

        return new CreateWeeklyLeaguesResponse(weekStartUtc, weekEndUtc, leagues);
    }

    private static string? ValidateLeagueTierRules(IReadOnlyList<LeagueTierRule> rules)
    {
        if (rules.Count == 0)
        {
            return "At least one active league tier rule is required.";
        }

        if (rules[0].MinXp != 0)
        {
            return "The first active tier must start at 0 XP.";
        }

        for (var index = 0; index < rules.Count; index++)
        {
            var rule = rules[index];

            if (rule.MaxXp is not null && rule.MaxXp < rule.MinXp)
            {
                return $"The {rule.TierName} tier has an invalid XP range.";
            }

            var isLastRule = index == rules.Count - 1;

            if (!isLastRule)
            {
                if (rule.MaxXp is null)
                {
                    return "Only the final active tier can have no maximum XP.";
                }

                var nextRule = rules[index + 1];

                if (nextRule.MinXp != rule.MaxXp.Value + 1)
                {
                    return "Active tier ranges must be continuous, with no gaps or overlaps.";
                }
            }
            else if (rule.MaxXp is not null)
            {
                return "The final active tier must have no maximum XP.";
            }
        }

        return null;
    }
}
