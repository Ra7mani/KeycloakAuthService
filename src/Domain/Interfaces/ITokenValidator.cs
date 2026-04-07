using KeycloakAuthService.Domain.Common;
using KeycloakAuthService.Domain.Entities;

namespace KeycloakAuthService.Domain.Interfaces;


public interface ITokenValidator
{
   
    Task<Result<AppUser>> ValidateTokenAsync(string token, CancellationToken cancellationToken = default);
}

