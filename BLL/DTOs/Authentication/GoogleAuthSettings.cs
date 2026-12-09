namespace BLL.DTOs.Authentication;

/// <summary>
/// Strongly-typed configuration settings for Google ID token verification.
/// </summary>
public class GoogleAuthSettings
{
    public const string SectionName = "GoogleAuth";

    /// <summary>
    /// Primary Google OAuth 2.0 Client ID accepted as a valid token audience.
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Additional Google OAuth 2.0 Client IDs (e.g., Android/iOS/web) accepted as valid audiences.
    /// </summary>
    public List<string> AdditionalClientIds { get; set; } = [];

    /// <summary>
    /// Google OpenID Connect JSON Web Key Set endpoint.
    /// </summary>
    public string JwksUrl { get; set; } = "https://www.googleapis.com/oauth2/v3/certs";

    /// <summary>
    /// Duration in minutes to cache Google's public signing keys before refreshing.
    /// </summary>
    public int JwksCacheMinutes { get; set; } = 60;

    /// <summary>
    /// Returns all distinct, non-empty configured Google OAuth Client IDs.
    /// </summary>
    public IReadOnlyList<string> GetAllowedClientIds() =>
        new[] { ClientId }
            .Concat(AdditionalClientIds ?? [])
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
}
