using CarbonKickers.Application.Users;
using CarbonKickers.Infrastructure.Data;
using CarbonKickers.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CarbonKickers.Infrastructure.Services;

public sealed class UserProfileService : IUserProfileService
{
    private readonly AppDbContext _db;

    public UserProfileService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<UserProfileResponse> GetProfileAsync(Guid userId)
    {
        var user = await _db
            .Users.AsNoTracking()
            .Include(item => item.DefaultBaselineTransportMode)
            .SingleOrDefaultAsync(item => item.Id == userId)
            ?? throw new KeyNotFoundException("User was not found.");

        var baselineMode = user.DefaultBaselineTransportMode is { IsActive: true }
            ? user.DefaultBaselineTransportMode
            : await _db
                .TransportModes.AsNoTracking()
                .Where(mode => mode.IsActive && mode.ModeName.ToLower() == "car")
                .FirstOrDefaultAsync()
                ?? await _db
                    .TransportModes.AsNoTracking()
                    .Where(mode => mode.IsActive)
                    .OrderByDescending(mode => mode.EmissionFactorPerKm)
                    .FirstOrDefaultAsync();

        return new UserProfileResponse(
            user.Id,
            user.Username,
            user.Email,
            baselineMode?.Id,
            baselineMode?.ModeName
        );
    }

    public async Task<UserProfileResponse> UpdateBaselineModeAsync(
        Guid userId,
        int transportModeId
    )
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("User was not found.");

        var mode = await _db.TransportModes.SingleOrDefaultAsync(item =>
            item.Id == transportModeId && item.IsActive
        )
            ?? throw new KeyNotFoundException(
                "Selected baseline transport mode was not found or is inactive."
            );

        user.DefaultBaselineTransportModeId = mode.Id;
        await _db.SaveChangesAsync();

        return new UserProfileResponse(
            user.Id,
            user.Username,
            user.Email,
            mode.Id,
            mode.ModeName
        );
    }
}
