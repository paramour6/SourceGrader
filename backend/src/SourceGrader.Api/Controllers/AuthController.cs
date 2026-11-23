using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Auth;
using SourceGrader.Api.Dtos;
using SourceGrader.Api.Services;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Controllers;

/// <summary>
/// Controller for registration and login.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController(IUserService userService, IJwtTokenService tokenService, ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>
    /// Creates a new student or instructor account. The password is hashed (BCrypt) by the service.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = await userService.RegisterAsync(new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Username = request.Username,
            EmailAddress = request.EmailAddress,
            Role = request.Role!.Value,
            Department = request.Department,
            Major = request.Major,
        }, request.Password, cancellationToken);

        logger.LogInformation("Registered user {UserId} ({Username}) as {Role}", user.Id, user.Username, user.Role);
        return CreatedAtAction(nameof(UserController.GetCurrent), "User", null, user.ToDto());
    }

    /// <summary>
    /// Validates credentials and returns a JWT to send as <c>Authorization: Bearer &lt;token&gt;</c>.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await userService.AuthenticateAsync(request.Username, request.Password, cancellationToken);
        var token = tokenService.CreateToken(user);

        logger.LogInformation("User {UserId} logged in", user.Id);
        return new LoginResponse(token.Token, token.ExpiresAtUtc, user.ToDto());
    }
}
