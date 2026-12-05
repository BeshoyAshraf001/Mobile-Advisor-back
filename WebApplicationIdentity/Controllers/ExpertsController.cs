using System.Security.Claims;
using BLL.DTOs.MobileAdvisor;
using BLL.Services.MobileAdvisor;
using DAL.Role;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApplicationIdentity.Controllers;
/// <summary>
/// Exposes HTTP endpoints for experts operations and delegates business work to application services.
/// </summary>
[Route("api/v1/experts")]
public class ExpertsController(IExpertService expertService) : BaseApiController
{
    /// <summary>
    /// Executes the list operation for experts Controller.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List([FromQuery] string? type = null, [FromQuery] double? minRating = null)
    {
        var result = await expertService.ListApprovedExpertsAsync(type, minRating);
        return HandleCollection(result);
    }
    /// <summary>
    /// Finds and returns the required application operation for experts Controller.
    /// </summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await expertService.GetExpertByIdAsync(id);
        return HandleResult(result);
    }
    /// <summary>
    /// Returns my Profile as part of the experts Controller workflow.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRolesExtensions.Expert)]
    public async Task<IActionResult> GetMyProfile()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await expertService.GetMyProfileAsync(userId);
        return HandleResult(result);
    }
    /// <summary>
    /// Updates my Profile as part of the experts Controller workflow.
    /// </summary>
    [HttpPut("me")]
    [Authorize(Roles = AppRolesExtensions.Expert)]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateExpertProfileDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await expertService.UpdateMyProfileAsync(userId, dto);
        return HandleResult(result);
    }
}
