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
    /// <summary>
    /// Uploads or replaces the authenticated expert's CV document.
    /// </summary>
    [HttpPost("me/cv")]
    [Authorize(Roles = AppRolesExtensions.Expert)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadMyCv([FromForm] UploadExpertCvDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await expertService.UploadMyCvAsync(userId, dto.File);
        return HandleResult(result);
    }
    /// <summary>
    /// Views or downloads the authenticated expert's uploaded CV document.
    /// </summary>
    [HttpGet("me/cv")]
    [Authorize(Roles = AppRolesExtensions.Expert)]
    public async Task<IActionResult> GetMyCv([FromQuery] bool download = false)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await expertService.GetMyCvAsync(userId);
        return HandleFileResult(result, download);
    }
}
