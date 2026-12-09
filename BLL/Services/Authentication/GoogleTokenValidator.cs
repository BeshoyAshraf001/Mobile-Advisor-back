using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using BLL.Common;
using BLL.DTOs.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BLL.Services.Authentication;

/// <summary>
/// Thread-safe in-memory cache for Google's OpenID Connect JSON Web Key Set.
/// </summary>
public sealed class GoogleJwksCache
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private JsonWebKeySet? _jwks;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    /// <summary>
    /// Returns cached signing keys or fetches fresh keys when expired or when <paramref name="forceRefresh"/> is true.
    /// </summary>
    public async Task<JsonWebKeySet> GetAsync(
        HttpClient httpClient,
        string jwksUrl,
        int cacheMinutes,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default
    )
    {
        if (!forceRefresh && _jwks is not null && DateTimeOffset.UtcNow < _expiresAt)
            return _jwks;

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            if (!forceRefresh && _jwks is not null && DateTimeOffset.UtcNow < _expiresAt)
                return _jwks;

            var jwksJson = await httpClient.GetStringAsync(jwksUrl, cancellationToken);
            var parsed = new JsonWebKeySet(jwksJson);
            _jwks = parsed;
            _expiresAt = DateTimeOffset.UtcNow.AddMinutes(Math.Max(1, cacheMinutes));
            return parsed;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}

/// <summary>
/// Validates Google ID tokens locally using Google's OIDC JWKS public keys.
/// </summary>
public class GoogleTokenValidator(
    HttpClient httpClient,
    IOptions<GoogleAuthSettings> settings,
    GoogleJwksCache jwksCache
) : IGoogleTokenValidator
{
    private static readonly string[] ValidGoogleIssuers =
    [
        "https://accounts.google.com",
        "accounts.google.com",
    ];

    private readonly GoogleAuthSettings _settings = settings.Value;

    /// <summary>
    /// Verifies the Google ID token signature, issuer, audience, expiry, and verified email claim.
    /// </summary>
    public async Task<ServiceResponse<GoogleTokenPayload>> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default
    )
    {
        var allowedClientIds = _settings.GetAllowedClientIds();
        if (
            allowedClientIds.Count == 0
            || !Uri.TryCreate(_settings.JwksUrl, UriKind.Absolute, out _)
        )
        {
            return ServiceResponse<GoogleTokenPayload>.Failure(
                ServiceResponseStatusCodes.InternalServerError,
                ServiceResponseMessages.GoogleAuthSettingsAreNotConfigured
            );
        }

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        if (string.IsNullOrWhiteSpace(idToken) || !handler.CanReadToken(idToken))
        {
            return ServiceResponse<GoogleTokenPayload>.Failure(
                ServiceResponseStatusCodes.Unauthorized,
                ServiceResponseMessages.InvalidGoogleIdToken
            );
        }

        string? keyId;
        try
        {
            keyId = handler.ReadJwtToken(idToken).Header.Kid;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return ServiceResponse<GoogleTokenPayload>.Failure(
                ServiceResponseStatusCodes.Unauthorized,
                ServiceResponseMessages.InvalidGoogleIdToken
            );
        }

        JsonWebKeySet jwks;
        try
        {
            jwks = await jwksCache.GetAsync(
                httpClient,
                _settings.JwksUrl,
                _settings.JwksCacheMinutes,
                forceRefresh: false,
                cancellationToken
            );

            if (
                !string.IsNullOrWhiteSpace(keyId)
                && !jwks.Keys.Any(k => string.Equals(k.Kid, keyId, StringComparison.Ordinal))
            )
            {
                jwks = await jwksCache.GetAsync(
                    httpClient,
                    _settings.JwksUrl,
                    _settings.JwksCacheMinutes,
                    forceRefresh: true,
                    cancellationToken
                );
            }
        }
        catch (Exception ex)
            when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return ServiceResponse<GoogleTokenPayload>.Failure(
                ServiceResponseStatusCodes.BadGateway,
                ServiceResponseMessages.FailedToVerifyGoogleToken
            );
        }

        ClaimsPrincipal principal;
        try
        {
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuers = ValidGoogleIssuers,
                ValidateAudience = true,
                ValidAudiences = allowedClientIds,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(2),
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = jwks.GetSigningKeys(),
            };

            principal = handler.ValidateToken(idToken, validationParameters, out _);
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return ServiceResponse<GoogleTokenPayload>.Failure(
                ServiceResponseStatusCodes.Unauthorized,
                ServiceResponseMessages.InvalidGoogleIdToken
            );
        }

        var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)?.Trim();
        var email = principal.FindFirstValue(JwtRegisteredClaimNames.Email)?.Trim();
        var emailVerifiedRaw = principal.FindFirstValue("email_verified");
        var emailVerified = string.Equals(
            emailVerifiedRaw,
            "true",
            StringComparison.OrdinalIgnoreCase
        );

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email))
        {
            return ServiceResponse<GoogleTokenPayload>.Failure(
                ServiceResponseStatusCodes.Unauthorized,
                ServiceResponseMessages.InvalidGoogleIdToken
            );
        }

        if (!emailVerified)
        {
            return ServiceResponse<GoogleTokenPayload>.Failure(
                ServiceResponseStatusCodes.Unauthorized,
                ServiceResponseMessages.GoogleEmailIsNotVerified
            );
        }

        var (firstName, lastName) = ExtractNames(principal, email);

        return ServiceResponse<GoogleTokenPayload>.Success(
            new GoogleTokenPayload(subject, email, emailVerified, firstName, lastName)
        );
    }

    private static (string FirstName, string LastName) ExtractNames(
        ClaimsPrincipal principal,
        string email
    )
    {
        var givenName = principal.FindFirstValue("given_name")?.Trim();
        var familyName = principal.FindFirstValue("family_name")?.Trim();
        if (!string.IsNullOrWhiteSpace(givenName))
        {
            return (
                Truncate(givenName, 100),
                Truncate(familyName ?? string.Empty, 50)
            );
        }

        var fullName = principal.FindFirstValue("name")?.Trim();
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            var parts = fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            return (
                Truncate(parts[0], 100),
                Truncate(parts.Length > 1 ? parts[1] : string.Empty, 50)
            );
        }

        var emailPrefix = email.Split('@', 2)[0];
        return (Truncate(emailPrefix, 100), string.Empty);
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
