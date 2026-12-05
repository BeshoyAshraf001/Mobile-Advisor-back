using BLL.DTOs.MobileAdvisor;
using BLL.Services.MobileAdvisor;
using DAL.Authorization;
using DAL.Role;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApplicationIdentity.Controllers;
/// <summary>
/// Exposes HTTP endpoints for admin operations and delegates business work to application services.
/// </summary>
[Route("api/v1/admin")]
[Authorize(Roles = AppRolesExtensions.Admin)]
public class AdminController(IAdminService adminService) : BaseApiController
{
    /// <summary>
    /// Executes the pending Experts operation for admin Controller.
    /// </summary>
    [HttpGet("experts/pending")]
    public async Task<IActionResult> PendingExperts()
    {
        var result = await adminService.GetPendingExpertsAsync();
        return HandleResult(result);
    }
    /// <summary>
    /// Approves expert as part of the admin Controller workflow.
    /// </summary>
    [HttpPost("experts/{expertId:int}/approval")]
    public async Task<IActionResult> ApproveExpert(int expertId, [FromBody] ExpertApprovalDto dto)
    {
        var result = await adminService.SetExpertApprovalAsync(expertId, dto.Approved);
        return HandleResult(result);
    }
    /// <summary>
    /// Updates user Status as part of the admin Controller workflow.
    /// </summary>
    [HttpPatch("users/{userId}/status")]
    public async Task<IActionResult> UpdateUserStatus(string userId, [FromBody] UpdateUserStatusDto dto)
    {
        var result = await adminService.SetUserActiveStatusAsync(userId, dto.IsActive);
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the list Specialties operation for admin Controller.
    /// </summary>
    [HttpGet("specialties")]
    [AllowAnonymous]
    public async Task<IActionResult> ListSpecialties()
    {
        var result = await adminService.ListSpecialtiesAsync();
        return HandleResult(result);
    }
    /// <summary>
    /// Creates specialty as part of the admin Controller workflow.
    /// </summary>
    [HttpPost("specialties")]
    public async Task<IActionResult> CreateSpecialty([FromBody] UpsertSpecialtyDto dto)
    {
        var result = await adminService.CreateSpecialtyAsync(dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the list Reports operation for admin Controller.
    /// </summary>
    [HttpGet("reports")]
    public async Task<IActionResult> ListReports()
    {
        var result = await adminService.ListReportsAsync();
        return HandleResult(result);
    }
    /// <summary>
    /// Handles report as part of the admin Controller workflow.
    /// </summary>
    [HttpPost("reports/{reportId:guid}/action")]
    public async Task<IActionResult> HandleReport(Guid reportId, [FromBody] ReportActionDto dto)
    {
        var result = await adminService.HandleReportAsync(reportId, dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the moderate Review operation for admin Controller.
    /// </summary>
    [HttpPost("reviews/{reviewId:guid}/moderate")]
    public async Task<IActionResult> ModerateReview(Guid reviewId, [FromBody] ReviewModerationDto dto)
    {
        var result = await adminService.ModerateReviewAsync(reviewId, dto);
        return HandleResult(result);
    }
}
