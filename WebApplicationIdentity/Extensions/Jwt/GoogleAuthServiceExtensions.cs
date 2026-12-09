using BLL.DTOs.Authentication;

namespace WebApplicationIdentity.Extensions.Jwt;

/// <summary>
/// Extension methods for binding Google authentication configuration settings.
/// </summary>
public static class GoogleAuthServiceExtensions
{
    /// <summary>
    /// Binds <see cref="GoogleAuthSettings"/> from configuration.
    /// </summary>
    public static IServiceCollection AddGoogleAuthConfiguration(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.Configure<GoogleAuthSettings>(
            configuration.GetSection(GoogleAuthSettings.SectionName)
        );
        return services;
    }
}
