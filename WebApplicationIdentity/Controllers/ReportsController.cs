using System.Security.Claims;
using BLL.DTOs.MobileAdvisor;
using BLL.Services.MobileAdvisor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApplicationIdentity.Controllers;
/// <summary>
/// Exposes HTTP endpoints for reports operations and delegates business work to application services.
/// </summary>
[Route("api/v1/reports")]
[Authorize]
public class ReportsController(IAdminService adminService) : BaseApiController
{
    /// <summary>
    /// Creates the required application operation for reports Controller.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReportDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await adminService.CreateReportAsync(userId, dto);
        return HandleResult(result);
    }
}
