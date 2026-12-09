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
    /// Lists expert applications, optionally filtered by approval status.
    /// </summary>
    [HttpGet("experts")]
    public async Task<IActionResult> ListExperts([FromQuery] string? status = null)
    {
        var result = await adminService.ListExpertApplicationsAsync(status);
        return HandleResult(result);
    }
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
    /// Returns full details and CV metadata for an expert application.
    /// </summary>
    [HttpGet("experts/{expertId:int}")]
    public async Task<IActionResult> GetExpertApplication(int expertId)
    {
        var result = await adminService.GetExpertApplicationByIdAsync(expertId);
        return HandleResult(result);
    }
    /// <summary>
    /// Streams or downloads an expert applicant's CV document.
    /// </summary>
    [HttpGet("experts/{expertId:int}/cv")]
    public async Task<IActionResult> GetExpertCv(int expertId, [FromQuery] bool download = false)
    {
        var result = await adminService.GetExpertCvAsync(expertId);
        return HandleFileResult(result, download);
    }
    /// <summary>
    /// Approves or rejects an expert application as part of the admin Controller workflow.
    /// </summary>
    [HttpPost("experts/{expertId:int}/approval")]
    public async Task<IActionResult> ApproveExpert(int expertId, [FromBody] ExpertApprovalDto dto)
    {
        var adminUserId = TryGetUserId(out var id) ? id : null;
        var result = await adminService.SetExpertApprovalAsync(expertId, dto, adminUserId);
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
