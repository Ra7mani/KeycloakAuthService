using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Application.Interfaces;
using KeycloakAuthService.Domain.Common;
using KeycloakAuthService.Domain.Interfaces;

namespace Infrastructure.Keycloak;


public sealed class KeycloakAuthService : IAuthService
{
    private readonly ITokenValidator _tokenValidator;
    public KeycloakAuthService(ITokenValidator tokenValidator)
    {
        _tokenValidator = tokenValidator ?? throw new ArgumentNullException(nameof(tokenValidator));
    }

   
    public async Task<Result<AuthUserDto>> ValidateTokenAsync(TokenRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var validationResult = await _tokenValidator.ValidateTokenAsync(request.AccessToken, cancellationToken)
            .ConfigureAwait(false);

        if (!validationResult.IsSuccess || validationResult.Value is null)
        {
            return Result<AuthUserDto>.Failure(validationResult.Error ?? "Token validation failed.");
        }

        var user = validationResult.Value;

        var dto = new AuthUserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Roles = user.Roles
        };

        return Result<AuthUserDto>.Success(dto);
    }
}

