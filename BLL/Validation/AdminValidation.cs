using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using DAL.Data;
using DAL.Enums.Reports;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BLL.Validation;

/// <summary>
/// Validation helpers for admin operations.
/// </summary>
public static class AdminValidation
{
    /// <summary>
    /// Validates new Specialty Code Async as part of the admin Validation workflow.
    /// </summary>
    public static async Task<ServiceResponse<SpecialtyDto>?> ValidateNewSpecialtyCodeAsync(
        AppDbContext dbContext,
        string code
    )
    {
        if (await dbContext.Specialties.AnyAsync(s => s.Code == code))
            return ServiceResponse<SpecialtyDto>.Failure(
                ServiceResponseStatusCodes.Conflict,
                ServiceResponseMessages.SpecialtyCodeAlreadyExists
            );

        return null;
    }

    /// <summary>
    /// Validates report Status as part of the admin Validation workflow.
    /// </summary>
    public static ServiceResponse<ReportDto>? ValidateReportStatus(
        string? rawStatus,
        out ReportStatus status
    )
    {
        if (
            string.IsNullOrWhiteSpace(rawStatus)
            || !Enum.TryParse(rawStatus.Trim(), ignoreCase: true, out status)
            || !Enum.IsDefined(status)
        )
        {
            status = default;
            return ServiceResponse<ReportDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.InvalidReportStatus
            );
        }

        return null;
    }
}
