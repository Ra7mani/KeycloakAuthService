using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Application.Interfaces;
using KeycloakAuthService.Domain.Common;

namespace KeycloakAuthService.Application.UseCases;


public sealed class LoginUseCase
{
    private readonly ILoginService _loginService;

    
    public LoginUseCase(ILoginService loginService)
    {
        _loginService = loginService ?? throw new ArgumentNullException(nameof(loginService));
    }

    
    public Task<Result<AuthResponseDto>> ExecuteAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return _loginService.LoginAsync(request, cancellationToken);
    }
}
