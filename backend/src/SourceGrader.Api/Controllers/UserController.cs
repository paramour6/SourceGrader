using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Auth;
using SourceGrader.Api.Dtos;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Controllers;

/// <summary>
/// Account/profile endpoints for the signed-in user. The user is always taken from the token,
/// so a caller can only read or change their own account.
/// </summary>
[ApiController]
[Authorize]
[Route("api/users")]
public class UserController(IUserService userService, ILogger<UserController> logger) : ControllerBase
{
    /// <summary>
    /// Gets the signed-in user's account.
    /// </summary>
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetCurrent(CancellationToken cancellationToken)
    {
        var user = await userService.GetByIdAsync(User.GetUserId(), cancellationToken)
            ?? throw new NotFoundException("The account no longer exists.");
        return user.ToDto();
    }

    /// <summary>
    /// Updates name, username, email and department/major. Role cannot be changed.
    /// </summary>
    [HttpPut("me")]
    public async Task<ActionResult<UserDto>> UpdateCurrent(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var updated = await userService.UpdateAsync(new User
        {
            Id = userId,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Username = request.Username,
            EmailAddress = request.EmailAddress,
            Department = request.Department,
            Major = request.Major,
        }, cancellationToken);

        logger.LogInformation("User {UserId} updated their profile", userId);
        return updated.ToDto();
    }

    /// <summary>
    /// Changes the signed-in user's password after verifying the current one.
    /// </summary>
    [HttpPut("me/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await userService.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword, cancellationToken);

        logger.LogInformation("User {UserId} changed their password", userId);
        return NoContent();
    }

    /// <summary>
    /// Deletes the signed-in user's account.
    /// </summary>
    [HttpDelete("me")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCurrent(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await userService.DeleteAsync(userId, cancellationToken);

        logger.LogInformation("User {UserId} deleted their account", userId);
        return NoContent();
    }
}
