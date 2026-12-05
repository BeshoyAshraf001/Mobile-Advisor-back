using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using BLL.Validation;
using DAL;
using DAL.Data;
using DAL.Entities;
using DAL.Enums.Experts;
using DAL.Enums.Reports;
using DAL.User;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Defines or implements the application operations for admin Service, coordinating validation, business rules, and data access.
/// </summary>
public class AdminService(
    AppDbContext dbContext,
    UserManager<AppUser> userManager
) : IAdminService
{
    /// <summary>
    /// Returns pending Experts Async as part of the admin Service workflow.
    /// </summary>
    public async Task<ServiceResponse<List<ExpertDto>>> GetPendingExpertsAsync()
    {
        var experts = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .Where(e => e.ApprovalStatus == ExpertApprovalStatus.Pending)
            .ToListAsync();

        return ServiceResponse<List<ExpertDto>>.Success(
            experts.Select(ExpertService.MapToDto).ToList()
        );
    }

    /// <summary>
    /// Executes the set Expert Approval Async operation for admin Service.
    /// </summary>
    public async Task<ServiceResponse<ExpertDto>> SetExpertApprovalAsync(
        int expertId,
        bool approved
    )
    {
        var expert = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .FirstOrDefaultAsync(e => e.Id == expertId);

        if (expert is null)
            return ServiceResponse<ExpertDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ExpertNotFound
            );

        expert.ApprovalStatus = approved
            ? ExpertApprovalStatus.Approved
            : ExpertApprovalStatus.Rejected;
        await dbContext.SaveChangesAsync();

        return ServiceResponse<ExpertDto>.Success(ExpertService.MapToDto(expert));
    }

    /// <summary>
    /// Executes the set User Active Status Async operation for admin Service.
    /// </summary>
    public async Task<ServiceResponse> SetUserActiveStatusAsync(string userId, bool isActive)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResponse.Failure(ServiceResponseStatusCodes.NotFound, ServiceResponseMessages.UserNotFound);

        user.IsActive = isActive;
        await userManager.UpdateAsync(user);
        return ServiceResponse.Success();
    }

    /// <summary>
    /// Executes the list Specialties Async operation for admin Service.
    /// </summary>
    public async Task<ServiceResponse<List<SpecialtyDto>>> ListSpecialtiesAsync()
    {
        var list = await dbContext
            .Specialties.Select(s => new SpecialtyDto
            {
                Id = s.Id,
                Code = s.Code,
                NameAr = s.NameAr,
                NameEn = s.NameEn,
                Description = s.Description,
            })
            .ToListAsync();

        return ServiceResponse<List<SpecialtyDto>>.Success(list);
    }

    /// <summary>
    /// Creates specialty Async as part of the admin Service workflow.
    /// </summary>
    public async Task<ServiceResponse<SpecialtyDto>> CreateSpecialtyAsync(UpsertSpecialtyDto dto)
    {
        var code = dto.Code.Trim().ToLowerInvariant();
        var codeError = await AdminValidation.ValidateNewSpecialtyCodeAsync(dbContext, code);
        if (codeError is not null)
            return codeError;

        var spec = new Specialty
        {
            Code = code,
            NameAr = dto.NameAr.Trim(),
            NameEn = dto.NameEn.Trim(),
            Description = dto.Description.Trim(),
        };

        dbContext.Specialties.Add(spec);
        await dbContext.SaveChangesAsync();

        return ServiceResponse<SpecialtyDto>.Success(
            new SpecialtyDto
            {
                Id = spec.Id,
                Code = spec.Code,
                NameAr = spec.NameAr,
                NameEn = spec.NameEn,
                Description = spec.Description,
            }
        );
    }

    /// <summary>
    /// Executes the list Reports Async operation for admin Service.
    /// </summary>
    public async Task<ServiceResponse<List<ReportDto>>> ListReportsAsync()
    {
        var reports = await dbContext
            .Reports.Include(r => r.Reporter)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReportDto
            {
                Id = r.Id,
                ReporterEmail = r.Reporter.Email ?? string.Empty,
                ConsultationId = r.ConsultationId,
                ReviewId = r.ReviewId,
                Reason = r.Reason,
                Status = r.Status.ToString(),
                AdminActionNote = r.AdminActionNote,
                CreatedAt = r.CreatedAt,
            })
            .ToListAsync();

        return ServiceResponse<List<ReportDto>>.Success(reports);
    }

    /// <summary>
    /// Creates report Async as part of the admin Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ReportDto>> CreateReportAsync(
        string reporterId,
        CreateReportDto dto
    )
    {
        var reporter = await userManager.FindByIdAsync(reporterId);
        if (reporter is null)
            return ServiceResponse<ReportDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ReporterNotFound
            );

        var report = new Report
        {
            ReporterId = reporterId,
            ConsultationId = dto.ConsultationId,
            ReviewId = dto.ReviewId,
            Reason = dto.Reason.Trim(),
            Status = ReportStatus.Pending,
        };

        dbContext.Reports.Add(report);
        await dbContext.SaveChangesAsync();

        return ServiceResponse<ReportDto>.Success(
            new ReportDto
            {
                Id = report.Id,
                ReporterEmail = reporter.Email ?? string.Empty,
                ConsultationId = report.ConsultationId,
                ReviewId = report.ReviewId,
                Reason = report.Reason,
                Status = report.Status.ToString(),
                CreatedAt = report.CreatedAt,
            }
        );
    }

    /// <summary>
    /// Handles report Async as part of the admin Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ReportDto>> HandleReportAsync(
        Guid reportId,
        ReportActionDto dto
    )
    {
        var report = await dbContext
            .Reports.Include(r => r.Reporter)
            .FirstOrDefaultAsync(r => r.Id == reportId);
        if (report is null)
            return ServiceResponse<ReportDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ReportNotFound
            );

        var statusError = AdminValidation.ValidateReportStatus(dto.Status, out var status);
        if (statusError is not null)
            return statusError;

        report.Status = status;
        report.AdminActionNote = dto.AdminActionNote?.Trim();
        report.ReviewedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();

        return ServiceResponse<ReportDto>.Success(
            new ReportDto
            {
                Id = report.Id,
                ReporterEmail = report.Reporter.Email ?? string.Empty,
                ConsultationId = report.ConsultationId,
                ReviewId = report.ReviewId,
                Reason = report.Reason,
                Status = report.Status.ToString(),
                AdminActionNote = report.AdminActionNote,
                CreatedAt = report.CreatedAt,
            }
        );
    }

    /// <summary>
    /// Executes the moderate Review Async operation for admin Service.
    /// </summary>
    public async Task<ServiceResponse> ModerateReviewAsync(Guid reviewId, ReviewModerationDto dto)
    {
        var review = await dbContext.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId);
        if (review is null)
            return ServiceResponse.Failure(ServiceResponseStatusCodes.NotFound, ServiceResponseMessages.ReviewNotFound);

        review.IsHidden = dto.IsHidden;
        review.ModerationNote = dto.ModerationNote?.Trim();
        await dbContext.SaveChangesAsync();
        return ServiceResponse.Success();
    }
}
