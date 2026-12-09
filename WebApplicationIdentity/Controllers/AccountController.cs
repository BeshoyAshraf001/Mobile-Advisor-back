using System.Security.Claims;
using BLL.DTOs.Authentication;
using BLL.DTOs.Users;
using BLL.Services.Authentication;
using BLL.Services.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApplicationIdentity.Controllers;
/// <summary>
/// Exposes HTTP endpoints for account operations and delegates business work to application services.
/// </summary>
[Route("api/v1/auth")]
public class AccountController(IAuthService authService, IUserService userService) : BaseApiController
{
    /// <summary>
    /// Registers the required application operation for account Controller.
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var result = await authService.RegisterAsync(dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Authenticates the required application operation for account Controller.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var result = await authService.LoginAsync(dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Authenticates or registers a user using a Google OpenID Connect ID token.
    /// </summary>
    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin(
        [FromBody] GoogleLoginDto dto,
        CancellationToken cancellationToken
    )
    {
        var result = await authService.GoogleLoginAsync(dto, cancellationToken);
        return HandleResult(result);
    }
    /// <summary>
    /// Signs out the required application operation for account Controller.
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var result = await authService.LogoutAsync();
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the me operation for account Controller.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await userService.GetUserByIdAsync(userId);
        return HandleResult(result);
    }
    /// <summary>
    /// Updates me as part of the account Controller workflow.
    /// </summary>
    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateUserDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await userService.UpdateUserAsync(userId, dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Changes password as part of the account Controller workflow.
    /// </summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await authService.ChangePasswordAsync(userId, dto);
        return HandleResult(result);
    }
}
