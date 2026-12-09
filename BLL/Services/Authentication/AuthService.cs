using BLL.Common;
using BLL.DTOs.Authentication;
using BLL.DTOs.Users;
using BLL.Validation;
using DAL;
using DAL.Data;
using DAL.Entities;
using DAL.Enums.Experts;
using DAL.Role;
using DAL.User;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services.Authentication;

/// <summary>
/// Defines or implements the application operations for auth Service, coordinating validation, business rules, and data access.
/// </summary>
public class AuthService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IJwtTokenGenerator jwtTokenGenerator,
    AppDbContext dbContext,
    IGoogleTokenValidator googleTokenValidator
) : IAuthService
{
    private const string GoogleLoginProvider = "Google";
    /// <summary>
    /// Registers async as part of the auth Service workflow.
    /// </summary>
    public async Task<ServiceResponse<UserDto>> RegisterAsync(RegisterDto dto)
    {
        var emailFormatError = AuthValidation.ValidateEmailFormat<UserDto>(dto.Email);
        if (emailFormatError is not null)
            return emailFormatError;

        var passwordError = AuthValidation.ValidatePasswordPresent<UserDto>(dto.Password);
        if (passwordError is not null)
            return passwordError;

        var emailError = await AuthValidation.ValidateEmailForRegistrationAsync<UserDto>(
            userManager,
            dto.Email
        );
        if (emailError is not null)
            return emailError;

        var (firstName, lastName) = (
            dto.FirstName?.Trim() ?? string.Empty,
            dto.LastName?.Trim() ?? string.Empty
        );
        var nameError = AuthValidation.RequireNotBlank<UserDto>(firstName, "Name is required.");
        if (nameError is not null)
            return nameError;
        if (firstName.Length < 2 || firstName.Length > 100 || lastName.Length > 50)
            return ServiceResponse<UserDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.FirstNameMustBe2100CharactersAndLastNameMustBe50CharactersOrFewer
            );

        var roleError = AuthValidation.ValidateRegistrationRole<UserDto>(dto.Role, out var targetRole);
        if (roleError is not null)
            return roleError;

        var user = new AppUser
        {
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
        };

        var result = await userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return ServiceResponse<UserDto>.Failure(ServiceResponseStatusCodes.BadRequest, errors);
        }

        await userManager.AddToRoleAsync(user, targetRole.ToString());
        await CreateExpertProfileIfNeededAsync(user, targetRole);

        var roles = await userManager.GetRolesAsync(user!);

        return ServiceResponse<UserDto>.Success(MapUserDto(user, roles));
    }

    /// <summary>
    /// Authenticates async as part of the auth Service workflow.
    /// </summary>
    public async Task<ServiceResponse<AuthResponseDto>> LoginAsync(LoginDto dto)
    {
        var emailFormatError = AuthValidation.ValidateEmailFormat<AuthResponseDto>(dto.Email);
        if (emailFormatError is not null)
            return emailFormatError;

        var passwordError = AuthValidation.ValidatePasswordPresent<AuthResponseDto>(dto.Password);
        if (passwordError is not null)
            return passwordError;

        var user = await userManager.FindByEmailAsync(dto.Email.Trim());
        var userError = AuthValidation.ValidateLoginUser<AuthResponseDto>(user);
        if (userError is not null)
            return userError;

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user!,
            dto.Password,
            lockoutOnFailure: true
        );

        var signInError = AuthValidation.ValidateSignInResult<AuthResponseDto>(signInResult);
        if (signInError is not null)
            return signInError;

        var roles = await userManager.GetRolesAsync(user!);
        if (roles.Contains(AppRolesExtensions.Expert))
        {
            var expertProfile = await dbContext.ExpertProfiles.FirstOrDefaultAsync(e =>
                e.UserId == user!.Id
            );
            if (expertProfile is not null && expertProfile.IsAvailable)
            {
                await dbContext.SaveChangesAsync();
            }
        }

        return await BuildAuthResponseAsync(user!, roles);
    }

    /// <summary>
    /// Authenticates an existing user or creates a new Identity user from a verified Google ID token.
    /// </summary>
    public async Task<ServiceResponse<AuthResponseDto>> GoogleLoginAsync(
        GoogleLoginDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var tokenBlankError = AuthValidation.RequireNotBlank<AuthResponseDto>(
            dto.IdToken,
            ServiceResponseMessages.GoogleIdTokenIsRequired
        );
        if (tokenBlankError is not null)
            return tokenBlankError;

        var roleError = AuthValidation.ValidateRegistrationRole<AuthResponseDto>(
            dto.Role,
            out var targetRole
        );
        if (roleError is not null)
            return roleError;

        var tokenResult = await googleTokenValidator.ValidateIdTokenAsync(
            dto.IdToken.Trim(),
            cancellationToken
        );
        if (!tokenResult.IsSuccess || tokenResult.Data is null)
        {
            return ServiceResponse<AuthResponseDto>.Failure(
                tokenResult.StatusCode,
                tokenResult.ErrorMessage ?? ServiceResponseMessages.InvalidGoogleIdToken
            );
        }

        var payload = tokenResult.Data;
        var user = await userManager.FindByLoginAsync(GoogleLoginProvider, payload.Subject);
        var linkedByLogin = user is not null;
        user ??= await userManager.FindByEmailAsync(payload.Email);

        if (user is null)
        {
            user = new AppUser
            {
                UserName = payload.Email,
                Email = payload.Email,
                EmailConfirmed = true,
                FirstName = payload.FirstName,
                LastName = payload.LastName,
                IsActive = true,
            };

            var createResult = await userManager.CreateAsync(user);
            var createError = IdentityValidation.CheckResult<AuthResponseDto>(createResult);
            if (createError is not null)
                return createError;

            var addRoleResult = await userManager.AddToRoleAsync(user, targetRole.ToString());
            var addRoleError = IdentityValidation.CheckResult<AuthResponseDto>(addRoleResult);
            if (addRoleError is not null)
                return addRoleError;

            await CreateExpertProfileIfNeededAsync(user, targetRole);
        }
        else
        {
            var activeError = AuthValidation.ValidateUserIsActive<AuthResponseDto>(user);
            if (activeError is not null)
                return activeError;

            if (await userManager.IsLockedOutAsync(user))
            {
                return ServiceResponse<AuthResponseDto>.Failure(
                    ServiceResponseStatusCodes.BadRequest,
                    ServiceResponseMessages.AccountIsLockedOutDueToMultipleFailedLoginAttempts
                );
            }

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                var updateResult = await userManager.UpdateAsync(user);
                var updateError = IdentityValidation.CheckResult<AuthResponseDto>(updateResult);
                if (updateError is not null)
                    return updateError;
            }
        }

        if (!linkedByLogin)
        {
            var linkError = await EnsureGoogleLoginLinkedAsync(user, payload.Subject);
            if (linkError is not null)
                return linkError;
        }

        var roles = await userManager.GetRolesAsync(user);
        return await BuildAuthResponseAsync(user, roles);
    }

    /// <summary>
    /// Signs out async as part of the auth Service workflow.
    /// </summary>
    public async Task<ServiceResponse> LogoutAsync()
    {
        await signInManager.SignOutAsync();
        return ServiceResponse.Success();
    }

    /// <summary>
    /// Changes password Async as part of the auth Service workflow.
    /// </summary>
    public async Task<ServiceResponse> ChangePasswordAsync(string userId, ChangePasswordDto dto)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResponse.Failure(ServiceResponseStatusCodes.NotFound, ServiceResponseMessages.UserNotFound);

        var result = await userManager.ChangePasswordAsync(
            user,
            dto.CurrentPassword,
            dto.NewPassword
        );
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return ServiceResponse.Failure(ServiceResponseStatusCodes.BadRequest, errors);
        }

        return ServiceResponse.Success();
    }

    private async Task CreateExpertProfileIfNeededAsync(AppUser user, AppRoles targetRole)
    {
        if (targetRole != AppRoles.Expert)
            return;

        var fullName = user.FullName;
        dbContext.ExpertProfiles.Add(
            new ExpertProfile
            {
                UserId = user.Id,
                NameAr = fullName,
                NameEn = fullName,
                ApprovalStatus = ExpertApprovalStatus.Pending,
                IsAvailable = true,
                IsOnline = false,
                ConsultationPrice = 0m,
                Currency = "EGP",
            }
        );
        await dbContext.SaveChangesAsync();
    }

    private async Task<ServiceResponse<AuthResponseDto>?> EnsureGoogleLoginLinkedAsync(
        AppUser user,
        string googleSubject
    )
    {
        var existingLogins = await userManager.GetLoginsAsync(user);
        if (
            existingLogins.Any(l =>
                l.LoginProvider == GoogleLoginProvider && l.ProviderKey == googleSubject
            )
        )
        {
            return null;
        }

        var addLoginResult = await userManager.AddLoginAsync(
            user,
            new UserLoginInfo(GoogleLoginProvider, googleSubject, GoogleLoginProvider)
        );
        return IdentityValidation.CheckResult<AuthResponseDto>(addLoginResult);
    }

    private async Task<ServiceResponse<AuthResponseDto>> BuildAuthResponseAsync(
        AppUser user,
        IList<string> roles
    )
    {
        var (token, expiresAt) = await jwtTokenGenerator.GenerateTokenAsync(user);

        return ServiceResponse<AuthResponseDto>.Success(
            new AuthResponseDto
            {
                Token = token,
                ExpiresAt = expiresAt,
                User = MapUserDto(user, roles),
            }
        );
    }

    private static UserDto MapUserDto(AppUser user, IList<string> roles) =>
        new()
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Name = user.FullName,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            IsActive = user.IsActive,
            Roles = roles,
        };
}
