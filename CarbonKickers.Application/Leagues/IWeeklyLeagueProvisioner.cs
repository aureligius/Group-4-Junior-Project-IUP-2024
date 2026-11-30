using CarbonKickers.Shared.Contracts;

namespace CarbonKickers.Application.Leagues;

public interface IWeeklyLeagueProvisioner
{
    Task<CreateWeeklyLeaguesResponse> EnsureCurrentWeekLeaguesAsync(
        bool throwOnInvalidRules = false,
        CancellationToken cancellationToken = default
    );
}
