using CarbonKickers.Shared.Contracts;

namespace CarbonKickers.Application.Users;

public interface IUserProfileService
{
    Task<UserProfileResponse> GetProfileAsync(Guid userId);

    Task<UserProfileResponse> UpdateBaselineModeAsync(Guid userId, int transportModeId);
}
