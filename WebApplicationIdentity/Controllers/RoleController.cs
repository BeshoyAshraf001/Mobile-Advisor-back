using BLL.DTOs.Roles;
using BLL.Services.Roles;
using DAL.Role;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApplicationIdentity.Controllers;

/// <summary>
/// Endpoints for managing roles and assigning/removing roles to users.
/// </summary>
/// <summary>
/// Exposes HTTP endpoints for role operations and delegates business work to application services.
/// </summary>
[Route("api/[controller]/[action]")]
[Authorize(Roles = AppRolesExtensions.Admin)]
public class RoleController(IRoleService roleService) : BaseApiController
{
    /// <summary>
    /// Retrieves all existing roles in the system.
    /// </summary>
    /// <summary>
    /// Returns all the required application operation for role Controller.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var result = await roleService.GetAllRolesAsync();
        return HandleResult(result);
    }

    /// <summary>
    /// Retrieves a specific role by its unique ID.
    /// </summary>
    /// <param name="id">The role ID.</param>
    /// <summary>
    /// Finds and returns the required application operation for role Controller.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id)
    {
        var result = await roleService.GetRoleByIdAsync(id);
        return HandleResult(result);
    }

    /// <summary>
    /// Creates a new role.
    /// </summary>
    /// <param name="dto">The role creation information.</param>
    [
        HttpPost,
        ProducesResponseType(StatusCodes.Status200OK),
        ProducesResponseType(StatusCodes.Status400BadRequest),
        ProducesResponseType(StatusCodes.Status409Conflict)
    ]
    /// <summary>
    /// Creates the required application operation for role Controller.
    /// </summary>
    public async Task<IActionResult> Create([FromBody] CreateRoleDto dto)
    {
        var result = await roleService.CreateRoleAsync(dto);
        return HandleResult(result);
    }

    /// <summary>
    /// Updates the name and description of an existing role.
    /// </summary>
    /// <param name="id">The role ID.</param>
    /// <param name="dto">The updated role data.</param>
    /// <summary>
    /// Updates the required application operation for role Controller.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateRoleDto dto)
    {
        var result = await roleService.UpdateRoleAsync(id, dto);
        return HandleResult(result);
    }

    /// <summary>
    /// Deletes a role from the system.
    /// </summary>
    /// <param name="id">The role ID.</param>
    /// <summary>
    /// Deletes the required application operation for role Controller.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id)
    {
        var result = await roleService.DeleteRoleAsync(id);
        return HandleResult(result);
    }

    /// <summary>
    /// Assigns a specified role to a user.
    /// </summary>
    /// <param name="dto">User ID and Role Name.</param>
    /// <summary>
    /// Executes the assign Role operation for role Controller.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignRole([FromBody] UserRoleDto dto)
    {
        var result = await roleService.AssignRoleToUserAsync(dto);
        return HandleResult(result);
    }

    /// <summary>
    /// Removes a specified role from a user.
    /// </summary>
    /// <param name="dto">User ID and Role Name.</param>
    /// <summary>
    /// Removes role as part of the role Controller workflow.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveRole([FromBody] UserRoleDto dto)
    {
        var result = await roleService.RemoveRoleFromUserAsync(dto);
        return HandleResult(result);
    }
}
