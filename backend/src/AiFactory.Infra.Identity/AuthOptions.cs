using System.ComponentModel.DataAnnotations;

namespace AiFactory.Infra.Identity;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    [Required(AllowEmptyStrings = false)]
    public string Issuer { get; set; } = "aifactory";

    [Required(AllowEmptyStrings = false)]
    public string Audience { get; set; } = "aifactory-api";

    [Required(AllowEmptyStrings = false)]
    [MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    [Range(60, 24 * 60 * 60)]
    public int TokenLifetimeSeconds { get; set; } = 8 * 60 * 60;

    [Required(AllowEmptyStrings = false)]
    public string AdminUsername { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string AdminPassword { get; set; } = string.Empty;
}
