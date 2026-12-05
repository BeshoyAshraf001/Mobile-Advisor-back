using BLL.DTOs.MobileAdvisor;
using BLL.Services.MobileAdvisor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static DAL.Role.AppRolesExtensions;

namespace WebApplicationIdentity.Controllers;
/// <summary>
/// Exposes HTTP endpoints for phones operations and delegates business work to application services.
/// </summary>
[Route("api/v1/phones")]
public class PhonesController(IPhoneService phoneService) : BaseApiController
{
    /// <summary>
    /// Executes the list operation for phones Controller.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List(
        [FromQuery] decimal? maxBudget = null,
        [FromQuery] string? brand = null,
        [FromQuery] bool? isNew = null
    )
    {
        var result = await phoneService.ListActivePhonesAsync(maxBudget, brand, isNew);
        return HandleCollection(result);
    }
    /// <summary>
    /// Executes the recommend operation for phones Controller.
    /// </summary>
    [HttpGet("recommend")]
    [AllowAnonymous]
    public async Task<IActionResult> Recommend(
        [FromQuery] decimal budget,
        [FromQuery] string[]? needs = null
    )
    {
        var result = await phoneService.RecommendPhonesAsync(budget, needs);
        return HandleCollection(result);
    }
    /// <summary>
    /// Executes the compare operation for phones Controller.
    /// </summary>
    [HttpPost("compare")]
    [AllowAnonymous]
    public async Task<IActionResult> Compare([FromBody] ComparePhonesDto dto)
    {
        var result = await phoneService.ComparePhonesAsync(dto);
        return HandleCollection(result);
    }
    /// <summary>
    /// Creates the required application operation for phones Controller.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Admin)]
    public async Task<IActionResult> Create([FromBody] UpsertPhoneDto dto)
    {
        var result = await phoneService.CreatePhoneAsync(dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Updates the required application operation for phones Controller.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Admin)]
    public async Task<IActionResult> Update(int id, [FromBody] UpsertPhoneDto dto)
    {
        var result = await phoneService.UpdatePhoneAsync(id, dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the archive operation for phones Controller.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Admin)]
    public async Task<IActionResult> Archive(int id)
    {
        var result = await phoneService.ArchivePhoneAsync(id);
        return HandleResult(result);
    }
}
