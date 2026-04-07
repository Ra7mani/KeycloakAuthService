using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Application.Interfaces;
using KeycloakAuthService.Domain.Common;

namespace KeycloakAuthService.Application.UseCases;

public sealed class ValidateTokenUseCase
{
    private readonly IAuthService _authService;

    
    public ValidateTokenUseCase(IAuthService authService)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
    }

    
    public Task<Result<AuthUserDto>> ExecuteAsync(TokenRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return _authService.ValidateTokenAsync(request, cancellationToken);
    }
}

