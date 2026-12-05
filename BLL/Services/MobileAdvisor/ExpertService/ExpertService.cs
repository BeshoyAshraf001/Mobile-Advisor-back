using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using BLL.Validation;
using DAL.Data;
using DAL.Entities;
using DAL.Enums.Experts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Defines or implements the application operations for expert Service, coordinating validation, business rules, and data access.
/// </summary>
public class ExpertService(AppDbContext dbContext) : IExpertService
{
    /// <summary>
    /// Executes the list Approved Experts Async operation for expert Service.
    /// </summary>
    public async Task<ServiceResponse<List<ExpertDto>>> ListApprovedExpertsAsync(
        string? type = null,
        double? minRating = null
    )
    {
        var query = dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .Where(e =>
                e.ApprovalStatus == ExpertApprovalStatus.Approved
                && e.IsAvailable
                && e.User.IsActive
            );

        if (
            !string.IsNullOrWhiteSpace(type)
            && !type.Equals("all", StringComparison.OrdinalIgnoreCase)
        )
        {
            var normalized = type.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.ExpertSpecialties.Any(es => es.Specialty.Code == normalized)
            );
        }

        if (minRating.HasValue)
        {
            query = query.Where(e => e.Rating >= minRating.Value);
        }

        var experts = await query
            .OrderByDescending(e => e.Rating)
            .ThenByDescending(e => e.ConsultationCount)
            .ToListAsync();

        return ServiceResponse<List<ExpertDto>>.Success(experts.Select(MapToDto).ToList());
    }

    /// <summary>
    /// Returns expert By Id Async as part of the expert Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ExpertDto>> GetExpertByIdAsync(int id)
    {
        var expert = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .FirstOrDefaultAsync(e =>
                e.Id == id && e.ApprovalStatus == ExpertApprovalStatus.Approved
            );

        if (expert is null)
            return ServiceResponse<ExpertDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ExpertNotFound
            );

        return ServiceResponse<ExpertDto>.Success(MapToDto(expert));
    }

    /// <summary>
    /// Returns my Profile Async as part of the expert Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ExpertDto>> GetMyProfileAsync(string userId)
    {
        var expert = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (expert is null)
            return ServiceResponse<ExpertDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ExpertProfileNotFound
            );

        return ServiceResponse<ExpertDto>.Success(MapToDto(expert));
    }

    /// <summary>
    /// Updates my Profile Async as part of the expert Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ExpertDto>> UpdateMyProfileAsync(
        string userId,
        UpdateExpertProfileDto dto
    )
    {
        var priceError = CommonValidation.RequireNonNegative<ExpertDto>(
            dto.ConsultationPrice,
            "Consultation price cannot be negative."
        );
        if (priceError is not null)
            return priceError;

        var expert = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (expert is null)
            return ServiceResponse<ExpertDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ExpertProfileNotFound
            );

        if (!string.IsNullOrWhiteSpace(dto.NameAr))
            expert.NameAr = dto.NameAr.Trim();
        if (!string.IsNullOrWhiteSpace(dto.NameEn))
            expert.NameEn = dto.NameEn.Trim();
        expert.Bio = dto.Bio.Trim();
        expert.ExperienceYears = dto.ExperienceYears;
        expert.ConsultationPrice = dto.ConsultationPrice;
        expert.IsAvailable = dto.IsAvailable;
        expert.IsOnline = dto.IsOnline;

        if (dto.SpecialtyCodes.Count > 0)
        {
            var normalizedCodes = dto
                .SpecialtyCodes.Select(c => c.Trim().ToLowerInvariant())
                .Distinct()
                .ToList();
            var matchedSpecialties = await dbContext
                .Specialties.Where(s => normalizedCodes.Contains(s.Code))
                .ToListAsync();

            expert.ExpertSpecialties.Clear();
            foreach (var spec in matchedSpecialties)
            {
                expert.ExpertSpecialties.Add(
                    new ExpertSpecialty { ExpertProfileId = expert.Id, SpecialtyId = spec.Id }
                );
            }
        }

        await dbContext.SaveChangesAsync();
        return ServiceResponse<ExpertDto>.Success(MapToDto(expert));
    }

    /// <summary>
    /// Maps to Dto as part of the expert Service workflow.
    /// </summary>
    public static ExpertDto MapToDto(ExpertProfile e) =>
        new()
        {
            Id = e.Id,
            UserId = e.UserId,
            Name = new LocalizedTextDto
            {
                Ar = string.IsNullOrWhiteSpace(e.NameAr) ? e.User.FullName : e.NameAr,
                En = string.IsNullOrWhiteSpace(e.NameEn) ? e.User.FullName : e.NameEn,
            },
            Bio = e.Bio,
            ExperienceYears = e.ExperienceYears,
            ApprovalStatus = e.ApprovalStatus.ToString(),
            IsAvailable = e.IsAvailable,
            IsOnline = e.IsOnline,
            ConsultationPrice = new MoneyDto
            {
                Amount = e.ConsultationPrice,
                Currency = e.Currency,
            },
            Rating = Math.Round(e.Rating, 2),
            ConsultationCount = e.ConsultationCount,
            Specialties = e.ExpertSpecialties.Select(es => es.Specialty.Code).ToList(),
        };
}
