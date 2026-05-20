using System.ComponentModel.DataAnnotations;

namespace AiFactory.Infra.Identity;

public sealed class KeycloakOptions
{
    public const string SectionName = "Authentication:Keycloak";

    [Required(AllowEmptyStrings = false)]
    [Url]
    public string Authority { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Audience { get; set; } = string.Empty;

    public bool RequireHttpsMetadata { get; set; }
}
