using CarbonKickers.Domain.Entities;
using CarbonKickers.Shared.Contracts;

namespace CarbonKickers.Application.Leagues;

public interface ILeagueService
{
    Task EnsureCurrentWeekLeaguesAsync();

    Task JoinEligibleCurrentLeagueAsync(User user);

    Task<CurrentLeagueResponse?> GetCurrentLeagueAsync(Guid userId);

    Task<IReadOnlyList<LeagueTierResponse>> GetTiersAsync();
}
