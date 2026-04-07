using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Domain.Common;

namespace KeycloakAuthService.Application.Interfaces;


public interface IAuthService
{
    Task<Result<AuthUserDto>> ValidateTokenAsync(TokenRequestDto request, CancellationToken cancellationToken = default);
}

