using FluentValidation;
using KeycloakAuthService.Application.UseCases;
using KeycloakAuthService.Application.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace KeycloakAuthService.Application;

    
public static class DependencyInjection
{
    
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Register use cases
        services.AddScoped<ValidateTokenUseCase>();
        services.AddScoped<LoginUseCase>();
        services.AddScoped<RegisterUseCase>();

        // Register validators
        services.AddScoped<IValidator<KeycloakAuthService.Application.DTOs.LoginRequestDto>, LoginRequestValidator>();
        services.AddScoped<IValidator<KeycloakAuthService.Application.DTOs.RegisterRequestDto>, RegisterRequestValidator>();

        return services;
    }
}

