namespace Uspeh.Api.Auth;

public sealed class JwtSettings
{
    public string Issuer { get; set; } = "Uspeh";
    public string Audience { get; set; } = "UspehClients";
    public string Key { get; set; } = string.Empty;
    public int ExpiresMinutes { get; set; } = 120;
}
