using System.Text.Json;
using System.Text.Json.Serialization;
using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Application.Interfaces;
using KeycloakAuthService.Domain.Common;
using KeycloakAuthService.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Keycloak;


public sealed class KeycloakLoginService : ILoginService
{
    private readonly KeycloakSettings _settings;
    private readonly HttpClient _httpClient;
    private readonly ITokenValidator _tokenValidator;
    private readonly ILogger<KeycloakLoginService> _logger;

    
    public KeycloakLoginService(
        IOptions<KeycloakSettings> options,
        HttpClient httpClient,
        ITokenValidator tokenValidator,
        ILogger<KeycloakLoginService> logger)
    {
        _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _tokenValidator = tokenValidator ?? throw new ArgumentNullException(nameof(tokenValidator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    
    public async Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        _logger.LogInformation("Login attempt for user: {UsernameOrEmail}", request.UsernameOrEmail);

        try
        {
            var tokenResponse = await GetTokenFromKeycloakAsync(request, cancellationToken);
            if (tokenResponse is null)
            {
                _logger.LogWarning("Keycloak authentication failed for user: {UsernameOrEmail}", request.UsernameOrEmail);
                return Result<AuthResponseDto>.Failure("Authentication failed. Invalid credentials.");
            }

            var userInfo = await GetUserInfoFromTokenAsync(tokenResponse.AccessToken, cancellationToken);
            if (userInfo is null)
            {
                _logger.LogWarning("Failed to retrieve user info from token");
                return Result<AuthResponseDto>.Failure("Failed to retrieve user information.");
            }

            var response = new AuthResponseDto
            {
                AccessToken = tokenResponse.AccessToken,
                TokenType = tokenResponse.TokenType ?? "Bearer",
                ExpiresIn = tokenResponse.ExpiresIn,
                User = userInfo
            };

            _logger.LogInformation("Login successful for user: {UsernameOrEmail}", request.UsernameOrEmail);
            return Result<AuthResponseDto>.Success(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for user: {UsernameOrEmail}", request.UsernameOrEmail);
            return Result<AuthResponseDto>.Failure("Login failed. Please try again.");
        }
    }

    private async Task<KeycloakTokenResponse?> GetTokenFromKeycloakAsync(LoginRequestDto request, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", _settings.ClientId),
            new KeyValuePair<string, string>("client_secret", _settings.ClientSecret),
            new KeyValuePair<string, string>("username", request.UsernameOrEmail),
            new KeyValuePair<string, string>("password", request.Password),
            new KeyValuePair<string, string>("grant_type", "password")
        });

        _logger.LogInformation("Requesting token from Keycloak: {TokenEndpoint}", _settings.TokenEndpoint);

        try
        {
            var response = await _httpClient.PostAsync(_settings.TokenEndpoint, content, cancellationToken);

            var jsonString = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogInformation("Keycloak response status: {StatusCode}, Body: {Body}", response.StatusCode, jsonString);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Keycloak token request failed with status {StatusCode}: {ErrorBody}", response.StatusCode, jsonString);
                return null;
            }

            var tokenResponse = JsonSerializer.Deserialize<KeycloakTokenResponse>(jsonString);
            return tokenResponse;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error communicating with Keycloak token endpoint");
            return null;
        }
    }

    private async Task<AuthUserDto?> GetUserInfoFromTokenAsync(string accessToken, CancellationToken cancellationToken)
    {
        var result = await _tokenValidator.ValidateTokenAsync(accessToken, cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            _logger.LogWarning("Token validation failed");
            return null;
        }

        var user = result.Value;
        return new AuthUserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Roles = user.Roles
        };
    }

    
    private sealed class KeycloakTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = default!;

        [JsonPropertyName("token_type")]
        public string? TokenType { get; set; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; }
    }
}
