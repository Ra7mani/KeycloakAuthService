namespace KeycloakAuthService.Application.DTOs;


public sealed class AuthResponseDto
{
    
    public string AccessToken { get; set; } = default!;

    
    public string TokenType { get; set; } = "Bearer";

    
    public int ExpiresIn { get; set; }

    
    public AuthUserDto User { get; set; } = default!;
}
