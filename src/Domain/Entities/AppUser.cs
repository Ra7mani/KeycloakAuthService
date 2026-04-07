namespace KeycloakAuthService.Domain.Entities;


public sealed class AppUser
{
  
    public string Id { get; }

   
    public string Username { get; }

    
    public string? Email { get; }

    
    public IReadOnlyCollection<string> Roles { get; }

    
    public AppUser(string id, string username, string? email, IEnumerable<string> roles)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Username = username ?? throw new ArgumentNullException(nameof(username));
        Email = email;
        Roles = roles?.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
                ?? Array.Empty<string>();
    }
}

