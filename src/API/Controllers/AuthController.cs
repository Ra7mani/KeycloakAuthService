using System.Net.Mime;
using FluentValidation;
using KeycloakAuthService.Application.DTOs;
using KeycloakAuthService.Application.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;


[ApiController]
[Route("api/auth")]
[Produces(MediaTypeNames.Application.Json)]
public sealed class AuthController : ControllerBase
{
    private readonly LoginUseCase _loginUseCase;
    private readonly RegisterUseCase _registerUseCase;
    private readonly IValidator<LoginRequestDto> _loginValidator;
    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly ILogger<AuthController> _logger;

   
    public AuthController(
        LoginUseCase loginUseCase,
        RegisterUseCase registerUseCase,
        IValidator<LoginRequestDto> loginValidator,
        IValidator<RegisterRequestDto> registerValidator,
        ILogger<AuthController> logger)
    {
        _loginUseCase = loginUseCase ?? throw new ArgumentNullException(nameof(loginUseCase));
        _registerUseCase = registerUseCase ?? throw new ArgumentNullException(nameof(registerUseCase));
        _loginValidator = loginValidator ?? throw new ArgumentNullException(nameof(loginValidator));
        _registerValidator = registerValidator ?? throw new ArgumentNullException(nameof(registerValidator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

   
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequestDto request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Register endpoint called for user: {Username}", request.Username);

        var validationResult = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _registerUseCase.ExecuteAsync(request, cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            _logger.LogWarning("Registration failed: {Error}", result.Error);
            return BadRequest(new { Error = result.Error ?? "Registration failed." });
        }

        _logger.LogInformation("User registered successfully: {Username}", request.Username);
        return Ok(result.Value);
    }

  
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Login endpoint called for user: {UsernameOrEmail}", request.UsernameOrEmail);

        var validationResult = await _loginValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _loginUseCase.ExecuteAsync(request, cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            _logger.LogWarning("Login failed: {Error}", result.Error);
            return Unauthorized(new { Error = result.Error ?? "Authentication failed." });
        }

        _logger.LogInformation("User logged in successfully: {UsernameOrEmail}", request.UsernameOrEmail);
        return Ok(result.Value);
    }
}


