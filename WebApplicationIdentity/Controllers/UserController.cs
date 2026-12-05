using System.Security.Claims;
using BLL.DTOs.Users;
using BLL.Services.Users;
using DAL.Role;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApplicationIdentity.Controllers;

/// <summary>
/// Endpoints for inspecting and managing user accounts and profiles.
/// </summary>
/// <summary>
/// Exposes HTTP endpoints for user operations and delegates business work to application services.
/// </summary>
[Route("api/[controller]/[action]")]
public class UserController(IUserService userService) : BaseApiController
{
    /// <summary>
    /// Retrieves the profile and roles of the currently authenticated user.
    /// </summary>
    [HttpGet, Authorize, ProducesResponseType(StatusCodes.Status200OK),
     ProducesResponseType(StatusCodes.Status401Unauthorized), ProducesResponseType(StatusCodes.Status404NotFound)]
    /// <summary>
    /// Executes the me operation for user Controller.
    /// </summary>
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await userService.GetUserByIdAsync(userId);
        return HandleResult(result);
    }

    /// <summary>
    /// Lists all registered users. Restricted to Administrators.
    /// </summary>
    /// <summary>
    /// Returns all the required application operation for user Controller.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll()
    {
        var result = await userService.GetAllUsersAsync();
        return HandleResult(result);
    }

    /// <summary>
    /// Retrieves a specific user by ID. Restricted to Administrators.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <summary>
    /// Finds and returns the required application operation for user Controller.
    /// </summary>
    [HttpGet("{id}")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id)
    {
        var result = await userService.GetUserByIdAsync(id);
        return HandleResult(result);
    }

    /// <summary>
    /// Updates user details.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="dto">The updated user properties.</param>
    /// <summary>
    /// Updates the required application operation for user Controller.
    /// </summary>
    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateUserDto dto)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);

        // Allow users to update their own profile, or admins to update any profile
        if (currentUserId != id && !isAdmin)
        {
            return Forbid();
        }

        var result = await userService.UpdateUserAsync(id, dto);
        return HandleResult(result);
    }

    /// <summary>
    /// Deletes a user account. Restricted to Administrators.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <summary>
    /// Deletes the required application operation for user Controller.
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id)
    {
        var result = await userService.DeleteUserAsync(id);
        return HandleResult(result);
    }
}
