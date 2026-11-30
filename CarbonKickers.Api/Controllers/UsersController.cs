using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using CarbonKickers.Application.Users;
using CarbonKickers.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarbonKickers.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserSearchService _userSearchService;
    private readonly IUserProfileService _userProfileService;

    public UsersController(
        IUserSearchService userSearchService,
        IUserProfileService userProfileService
    )
    {
        _userSearchService = userSearchService;
        _userProfileService = userProfileService;
    }

    [HttpGet("me/profile")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileResponse>> GetMyProfile()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await _userProfileService.GetProfileAsync(userId));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpPut("me/baseline")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileResponse>> UpdateBaseline(
        UpdateBaselineTransportModeRequest request
    )
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(
                await _userProfileService.UpdateBaselineModeAsync(userId, request.TransportModeId)
            );
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<UserSearchResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserSearchResponse>>> Search(
        [FromQuery, Required, StringLength(50, MinimumLength = 2)] string query
    )
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var users = await _userSearchService.SearchAsync(userId, query);

        return Ok(users);
    }
}
