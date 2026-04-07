using System.Security.Claims;
using System.Text.Json;
using Infrastructure.Keycloak;
using KeycloakAuthService.Application.Interfaces;
using KeycloakAuthService.Domain.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure;


public static class DependencyInjection
{
    
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var keycloakSection = configuration.GetSection("Keycloak");
        services.Configure<KeycloakSettings>(keycloakSection);

        // Register infrastructure services
        services.AddScoped<ITokenValidator, KeycloakTokenValidator>();
        services.AddScoped<IAuthService, global::Infrastructure.Keycloak.KeycloakAuthService>();
        services.AddHttpClient<ILoginService, KeycloakLoginService>();
        services.AddHttpClient<IRegistrationService, KeycloakRegistrationService>();

        // Configure JWT bearer authentication using Keycloak's OIDC metadata.
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            var settings = keycloakSection.Get<KeycloakSettings>() ?? throw new InvalidOperationException("Keycloak configuration is missing.");

            options.Authority = settings.Authority;
            options.Audience = settings.ClientId;
            options.RequireHttpsMetadata = settings.RequireHttpsMetadata;

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = settings.Authority,
                ValidateAudience = true,
                ValidAudience = settings.ClientId,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.FromMinutes(2)
            };

            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    var principal = context.Principal;
                    if (principal?.Identity is not ClaimsIdentity identity)
                    {
                        return Task.CompletedTask;
                    }

                    var realmAccessJson = principal.FindFirst("realm_access")?.Value;
                    if (string.IsNullOrWhiteSpace(realmAccessJson))
                    {
                        return Task.CompletedTask;
                    }

                    try
                    {
                        using var document = JsonDocument.Parse(realmAccessJson);
                        if (!document.RootElement.TryGetProperty("roles", out var rolesElement) ||
                            rolesElement.ValueKind != JsonValueKind.Array)
                        {
                            return Task.CompletedTask;
                        }

                        foreach (var roleElement in rolesElement.EnumerateArray())
                        {
                            var role = roleElement.GetString();
                            if (!string.IsNullOrWhiteSpace(role))
                            {
                                identity.AddClaim(new Claim(ClaimTypes.Role, role));
                            }
                        }
                    }
                    catch
                    {
                        // Ignore parsing errors; roles will simply not be added.
                    }

                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("admin"));
        });

        return services;
    }
}


