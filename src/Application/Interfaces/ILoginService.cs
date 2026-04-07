using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Domain.Common;

namespace KeycloakAuthService.Application.Interfaces;


public interface ILoginService
{ 
    Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
}
