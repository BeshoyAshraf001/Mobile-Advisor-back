using BLL.Common;

namespace BLL.Services.Authentication;

/// <summary>
/// Verified identity claims extracted from a Google ID token.
/// </summary>
public record GoogleTokenPayload(
    string Subject,
    string Email,
    bool EmailVerified,
    string FirstName,
    string LastName
);

/// <summary>
/// Validates Google OpenID Connect ID tokens against Google's signing keys and configured client IDs.
/// </summary>
public interface IGoogleTokenValidator
{
    Task<ServiceResponse<GoogleTokenPayload>> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default
    );
}
