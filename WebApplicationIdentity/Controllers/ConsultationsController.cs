using System.Security.Claims;
using BLL.DTOs.MobileAdvisor;
using BLL.Services.MobileAdvisor;
using DAL.Data;
using DAL.Role;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WebApplicationIdentity.Hubs;

namespace WebApplicationIdentity.Controllers;
/// <summary>
/// Exposes HTTP endpoints for consultations operations and delegates business work to application services.
/// </summary>
[Route("api/v1/consultations")]
[Authorize]
public class ConsultationsController(
    IConsultationService consultationService,
    IHubContext<ConsultationChatHub> chatHubContext,
    AppDbContext dbContext) : BaseApiController
{
    /// <summary>
    /// Executes the list operation for consultations Controller.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var result = await consultationService.ListMyConsultationsAsync(userId, isAdmin);
        return HandleCollection(result);
    }
    /// <summary>
    /// Creates request as part of the consultations Controller workflow.
    /// </summary>
    [HttpPost("requests")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> CreateRequest([FromForm] CreateConsultationRequestDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.CreateRequestAsync(userId, dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the assign Expert operation for consultations Controller.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> AssignExpert([FromBody] AssignExpertDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.AssignExpertAsync(userId, dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Finds and returns the required application operation for consultations Controller.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var result = await consultationService.GetConsultationAsync(id, userId, isAdmin);
        return HandleResult(result);
    }
    /// <summary>
    /// Returns attachment as part of the consultations Controller workflow.
    /// </summary>
    [HttpGet("{id:guid}/attachments/{attachmentId:guid}")]
    public async Task<IActionResult> GetAttachment(Guid id, Guid attachmentId)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var result = await consultationService.GetAttachmentAsync(id, attachmentId, userId, isAdmin);
        if (!result.IsSuccess) return StatusCode(result.StatusCode, new { status = result.StatusCode, message = result.ErrorMessage });
        return File(result.Data.Bytes, result.Data.ContentType, result.Data.FileName);
    }
    /// <summary>
    /// Executes the expert Review operation for consultations Controller.
    /// </summary>
    [HttpPost("{id:guid}/expert-review")]
    [Authorize(Roles = AppRolesExtensions.Expert)]
    public async Task<IActionResult> ExpertReview(Guid id, [FromBody] ExpertReviewDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.ExpertReviewAsync(id, userId, dto);
        if (result.IsSuccess && result.Data is not null)
        {
            await NotifyConsultationStatusAsync(id, result.Data.Status, result.Data.PaymentStatus);
        }
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the customer Approval operation for consultations Controller.
    /// </summary>
    [HttpPost("{id:guid}/customer-approval")]
    public async Task<IActionResult> CustomerApproval(Guid id, [FromBody] CustomerPriceApprovalDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.CustomerApprovePriceAsync(id, userId, dto);
        if (result.IsSuccess && result.Data is not null)
        {
            await NotifyConsultationStatusAsync(id, result.Data.Status, result.Data.PaymentStatus);
        }
        return HandleResult(result);
    }
    /// <summary>
    /// Submits recommendation as part of the consultations Controller workflow.
    /// </summary>
    [HttpPost("{id:guid}/recommendation")]
    [Authorize(Roles = AppRolesExtensions.Expert)]
    public async Task<IActionResult> SubmitRecommendation(Guid id, [FromBody] SubmitRecommendationDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.SubmitRecommendationAsync(id, userId, dto);
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the list Messages operation for consultations Controller.
    /// </summary>
    [HttpGet("{id:guid}/messages")]
    public async Task<IActionResult> ListMessages(Guid id)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var result = await consultationService.ListMessagesAsync(id, userId, isAdmin);
        return HandleCollection(result);
    }
    /// <summary>
    /// Sends message as part of the consultations Controller workflow.
    /// </summary>
    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> SendMessage(Guid id, [FromBody] SendMessageDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.SendMessageAsync(id, userId, dto);
        if (result.IsSuccess && result.Data is not null)
        {
            await chatHubContext.Clients
                .Group(ConsultationChatHub.GetGroupName(id.ToString()))
                .SendAsync("ReceiveMessage", result.Data);
        }
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the complete operation for consultations Controller.
    /// </summary>
    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var result = await consultationService.CompleteConsultationAsync(id, userId, isAdmin);
        return HandleResult(result);
    }
    /// <summary>
    /// Cancels the required application operation for consultations Controller.
    /// </summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var result = await consultationService.CancelConsultationAsync(id, userId, isAdmin);
        return HandleResult(result);
    }
    /// <summary>
    /// Submits rating as part of the consultations Controller workflow.
    /// </summary>
    [HttpPost("{id:guid}/rating")]
    public async Task<IActionResult> SubmitRating(Guid id, [FromBody] SubmitRatingDto dto)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.SubmitRatingAsync(id, userId, dto);
        return HandleResult(result);
    }

    private async Task NotifyConsultationStatusAsync(Guid id, string status, string? paymentStatus)
    {
        var participants = await dbContext.Consultations
            .AsNoTracking()
            .Where(consultation => consultation.Id == id)
            .Select(consultation => new
            {
                consultation.CustomerId,
                ExpertUserId = consultation.Expert == null ? null : consultation.Expert.UserId,
            })
            .FirstOrDefaultAsync();

        if (participants is null)
            return;

        var update = new { consultationId = id, status, paymentStatus };
        var participantUserIds = new[] { participants.CustomerId, participants.ExpertUserId }
            .OfType<string>()
            .Where(participantId => !string.IsNullOrWhiteSpace(participantId))
            .Distinct(StringComparer.Ordinal);

        foreach (var participantUserId in participantUserIds)
        {
            await chatHubContext.Clients
                .Group(ConsultationChatHub.GetUserGroupName(participantUserId))
                .SendAsync("ConsultationStatusChanged", update);
        }
    }
}
