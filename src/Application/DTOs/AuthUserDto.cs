namespace KeycloakAuthService.Application.DTOs;


public sealed class AuthUserDto
{
    
    public string Id { get; set; } = default!;

    
    public string Username { get; set; } = default!;

    
    public string? Email { get; set; }

   
    public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>();
}

