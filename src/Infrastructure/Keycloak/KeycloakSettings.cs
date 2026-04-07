using System;

namespace Infrastructure.Keycloak;


public sealed class KeycloakSettings
{
    
    public string BaseUrl { get; set; } = default!;

    
    public string Realm { get; set; } = default!;

   
    public string ClientId { get; set; } = default!;

    
    public string ClientSecret { get; set; } = default!;

    
    public bool RequireHttpsMetadata { get; set; } = true;

    
    public string Authority => $"{BaseUrl.TrimEnd('/')}/realms/{Realm}";

   
    public string MetadataAddress => $"{Authority}/.well-known/openid-configuration";

    public string TokenEndpoint => $"{Authority}/protocol/openid-connect/token";
}

