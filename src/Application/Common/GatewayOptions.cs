namespace Application.Common;

// Options bound from the "Gateway" config section. The key is empty in appsettings;
// the real value comes from the environment / Key Vault at runtime. When empty, the
// gateway-key middleware stays inert (useful for local dev).
public class GatewayOptions
{
    public const string SectionName = "Gateway";

    public string Key { get; set; } = string.Empty;
}
