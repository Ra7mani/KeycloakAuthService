using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Domain.Common;

namespace KeycloakAuthService.Application.Interfaces;


public interface IRegistrationService
{

    Task<Result<AuthResponseDto>> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);
}
