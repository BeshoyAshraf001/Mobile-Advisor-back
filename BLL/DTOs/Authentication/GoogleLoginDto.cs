using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Authentication;

/// <summary>
/// Data transfer object for signing in or registering via a Google ID token.
/// </summary>
public class GoogleLoginDto
{
    /// <summary>
    /// Google OpenID Connect ID token obtained by the client application.
    /// </summary>
    [Required(ErrorMessage = "Google ID token is required.")]
    public string IdToken { get; set; } = string.Empty;

    /// <summary>
    /// Optional role when creating a new account: "Customer" (default) or "Expert".
    /// </summary>
    public string? Role { get; set; }
}
