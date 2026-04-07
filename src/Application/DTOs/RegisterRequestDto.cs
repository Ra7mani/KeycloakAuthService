namespace KeycloakAuthService.Application.DTOs;


public sealed class RegisterRequestDto
{
   
    public string Username { get; set; } = default!;

   
    public string Email { get; set; } = default!;

   
    public string Password { get; set; } = default!;

    
    public string ConfirmPassword { get; set; } = default!;
}
