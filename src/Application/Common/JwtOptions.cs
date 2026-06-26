namespace Application.Common;

// Options bound from the "Jwt" config section. The secret is empty in appsettings;
// the real value comes from the environment / Key Vault at runtime.
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
}
