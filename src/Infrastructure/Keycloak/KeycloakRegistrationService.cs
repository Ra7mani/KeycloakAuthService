using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Application.Interfaces;
using KeycloakAuthService.Domain.Common;
using KeycloakAuthService.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Keycloak;


public sealed class KeycloakRegistrationService : IRegistrationService
{
    private readonly KeycloakSettings _settings;
    private readonly HttpClient _httpClient;
    private readonly ILogger<KeycloakRegistrationService> _logger;

    
    public KeycloakRegistrationService(
        IOptions<KeycloakSettings> options,
        HttpClient httpClient,
        ILogger<KeycloakRegistrationService> logger)
    {
        _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    
    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        _logger.LogInformation("Registration attempt for user: {Username}", request.Username);

        try
        {
            // Create user in Keycloak
            var userCreated = await CreateUserInKeycloakAsync(request, cancellationToken);
            if (!userCreated)
            {
                _logger.LogWarning("Failed to create user in Keycloak: {Username}", request.Username);
                return Result<AuthResponseDto>.Failure("User registration failed. User may already exist.");
            }

            // Now login to get the token
            var loginRequest = new LoginRequestDto
            {
                UsernameOrEmail = request.Username,
                Password = request.Password
            };

            var loginResult = await LoginAsync(loginRequest, cancellationToken);
            if (!loginResult.IsSuccess)
            {
                _logger.LogWarning("Login failed after registration for user: {Username}", request.Username);
                return Result<AuthResponseDto>.Failure("Registration successful, but login failed.");
            }

            _logger.LogInformation("Registration and login successful for user: {Username}", request.Username);
            return loginResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during registration for user: {Username}", request.Username);
            return Result<AuthResponseDto>.Failure("Registration failed. Please try again.");
        }
    }

    private async Task<bool> CreateUserInKeycloakAsync(RegisterRequestDto request, CancellationToken cancellationToken)
    {
        // Get admin token first
        var adminToken = await GetAdminTokenAsync(cancellationToken);
        if (string.IsNullOrEmpty(adminToken))
        {
            _logger.LogError("Failed to get admin token for user creation");
            return false;
        }

        var baseUrl = _settings.BaseUrl.TrimEnd('/');
        var usersUrl = $"{baseUrl}/admin/realms/{_settings.Realm}/users";

        var userData = new
        {
            username = request.Username,
            email = request.Email,
            enabled = true,
            emailVerified = false,
            credentials = new[]
            {
                new
                {
                    type = "password",
                    value = request.Password,
                    temporary = false
                }
            }
        };

        using var content = new StringContent(
            JsonSerializer.Serialize(userData),
            System.Text.Encoding.UTF8,
            "application/json");

        try
        {
            using var request_msg = new HttpRequestMessage(HttpMethod.Post, usersUrl)
            {
                Content = content
            };
            request_msg.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);

            var response = await _httpClient.SendAsync(request_msg, cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.Created)
            {
                _logger.LogInformation("User created in Keycloak: {Username}", request.Username);
                return true;
            }

            if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                _logger.LogWarning("User already exists in Keycloak: {Username}", request.Username);
                return false;
            }

            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Keycloak user creation failed: {StatusCode}, {ErrorBody}", response.StatusCode, errorBody);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user in Keycloak: {Username}", request.Username);
            return false;
        }
    }

    private async Task<string?> GetAdminTokenAsync(CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", _settings.ClientId),
            new KeyValuePair<string, string>("client_secret", _settings.ClientSecret),
            new KeyValuePair<string, string>("grant_type", "client_credentials")
        });

        try
        {
            var response = await _httpClient.PostAsync(_settings.TokenEndpoint, content, cancellationToken);
            var jsonString = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to get admin token: {StatusCode}", response.StatusCode);
                return null;
            }

            var tokenResponse = JsonSerializer.Deserialize<KeycloakTokenResponse>(jsonString);
            return tokenResponse?.AccessToken;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting admin token");
            return null;
        }
    }

    private async Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", _settings.ClientId),
            new KeyValuePair<string, string>("client_secret", _settings.ClientSecret),
            new KeyValuePair<string, string>("username", request.UsernameOrEmail),
            new KeyValuePair<string, string>("password", request.Password),
            new KeyValuePair<string, string>("grant_type", "password")
        });

        try
        {
            var response = await _httpClient.PostAsync(_settings.TokenEndpoint, content, cancellationToken);
            var jsonString = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Login failed: {StatusCode}", response.StatusCode);
                return Result<AuthResponseDto>.Failure("Login failed. Invalid credentials.");
            }

            var tokenResponse = JsonSerializer.Deserialize<KeycloakTokenResponse>(jsonString);
            if (tokenResponse is null)
            {
                return Result<AuthResponseDto>.Failure("Failed to parse token response.");
            }

            var response_obj = new AuthResponseDto
            {
                AccessToken = tokenResponse.AccessToken,
                TokenType = tokenResponse.TokenType ?? "Bearer",
                ExpiresIn = tokenResponse.ExpiresIn,
                User = new AuthUserDto
                {
                    Id = "user-id",
                    Username = request.UsernameOrEmail,
                    Email = request.UsernameOrEmail,
                    Roles = new[] { "user" }
                }
            };

            return Result<AuthResponseDto>.Success(response_obj);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return Result<AuthResponseDto>.Failure("Login failed.");
        }
    }

    private sealed class KeycloakTokenResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = default!;

        [System.Text.Json.Serialization.JsonPropertyName("token_type")]
        public string? TokenType { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
