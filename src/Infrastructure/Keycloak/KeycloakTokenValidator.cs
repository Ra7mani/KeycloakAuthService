using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using KeycloakAuthService.Domain.Common;
using KeycloakAuthService.Domain.Entities;
using KeycloakAuthService.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Keycloak;


public sealed class KeycloakTokenValidator : ITokenValidator
{
    private readonly KeycloakSettings _settings;
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configurationManager;
    private readonly ILogger<KeycloakTokenValidator> _logger;

   
    public KeycloakTokenValidator(IOptions<KeycloakSettings> options, ILogger<KeycloakTokenValidator> logger)
    {
        _settings = options.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var retriever = new HttpDocumentRetriever
        {
            RequireHttps = _settings.RequireHttpsMetadata
        };

        _configurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            _settings.MetadataAddress,
            new OpenIdConnectConfigurationRetriever(),
            retriever);
    }

   
    public async Task<Result<AppUser>> ValidateTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Result<AppUser>.Failure("Access token must be provided.");
        }

        _logger?.LogInformation("Starting token validation");

        OpenIdConnectConfiguration config;
        try
        {
            _logger?.LogInformation("Fetching Keycloak configuration from: {MetadataAddress}", _settings.MetadataAddress);
            config = await _configurationManager.GetConfigurationAsync(cancellationToken)
                .ConfigureAwait(false);
            _logger?.LogInformation("Keycloak configuration fetched successfully");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Unable to retrieve Keycloak configuration");
            return Result<AppUser>.Failure("Unable to retrieve Keycloak configuration.");
        }

        var validationParameters = new TokenValidationParameters
        {
            ValidIssuer = _settings.Authority,
            ValidateIssuer = true,
            ValidAudiences = new[] { _settings.ClientId, "account" },
            ValidateAudience = true,
            IssuerSigningKeys = config.SigningKeys,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        };

        _logger?.LogInformation("Token validation parameters: Issuer={Issuer}, Audiences={Audiences}",
            _settings.Authority, string.Join(",", _settings.ClientId, "account"));

        var handler = new JwtSecurityTokenHandler();

        try
        {
            var principal = handler.ValidateToken(token, validationParameters, out _);
            _logger.LogInformation("Token validated successfully");

            var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? principal.FindFirstValue("sub");

            if (string.IsNullOrWhiteSpace(subject))
            {
                _logger.LogWarning("Token does not contain a subject identifier");
                return Result<AppUser>.Failure("Token does not contain a subject identifier.");
            }

            var username = principal.FindFirstValue("preferred_username")
                           ?? principal.Identity?.Name
                           ?? subject;

            var email = principal.FindFirstValue(ClaimTypes.Email) ?? principal.FindFirstValue("email");

            var roles = ExtractRealmRoles(principal);

            _logger.LogInformation("User extracted from token: Id={Id}, Username={Username}, Email={Email}, Roles={Roles}",
                subject, username, email, string.Join(",", roles));

            var user = new AppUser(subject, username, email, roles);
            return Result<AppUser>.Success(user);
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogError(ex, "SecurityTokenException during token validation");
            return Result<AppUser>.Failure("Token validation failed.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during token validation");
            return Result<AppUser>.Failure("An unexpected error occurred while validating the token.");
        }
    }

    private static IEnumerable<string> ExtractRealmRoles(ClaimsPrincipal principal)
    {
        // Keycloak encodes realm roles in the "realm_access" claim as JSON:
        // { "roles": ["role1", "role2"] }
        var realmAccessClaim = principal.FindFirst("realm_access")?.Value;
        if (string.IsNullOrWhiteSpace(realmAccessClaim))
        {
            return Array.Empty<string>();
        }

        try
        {
            using var document = JsonDocument.Parse(realmAccessClaim);
            if (!document.RootElement.TryGetProperty("roles", out var rolesElement) ||
                rolesElement.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<string>();
            }

            var roles = rolesElement
                .EnumerateArray()
                .Select(r => r.GetString())
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r!);

            return roles
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }
}

