using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Application.Interfaces;
using KeycloakAuthService.Domain.Common;

namespace KeycloakAuthService.Application.UseCases;

public sealed class RegisterUseCase
{
    private readonly IRegistrationService _registrationService;

    
    public RegisterUseCase(IRegistrationService registrationService)
    {
        _registrationService = registrationService ?? throw new ArgumentNullException(nameof(registrationService));
    }

    public Task<Result<AuthResponseDto>> ExecuteAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return _registrationService.RegisterAsync(request, cancellationToken);
    }
}
