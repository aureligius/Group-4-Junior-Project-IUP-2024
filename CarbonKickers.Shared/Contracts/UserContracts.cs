using System.ComponentModel.DataAnnotations;

namespace CarbonKickers.Shared.Contracts;

public sealed record UserSearchResponse(
    Guid Id,
    string Username);

public sealed record UserProfileResponse(
    Guid Id,
    string Username,
    string Email,
    int? DefaultBaselineTransportModeId,
    string? DefaultBaselineTransportModeName);

public sealed class UpdateBaselineTransportModeRequest
{
    [Range(1, int.MaxValue)]
    public int TransportModeId { get; init; }
}