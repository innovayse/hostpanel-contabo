namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// Where Contabo answers, as its API documentation names it: the API on one host, the OAuth2 token endpoint on another,
/// both over HTTPS on the standard port.
/// </summary>
public static class ContaboConnectionDefaults
{
    /// <summary>
    /// The host name of the API.
    /// </summary>
    public const string ApiHost = "api.contabo.com";

    /// <summary>
    /// The host name of the OAuth2 provider.
    /// </summary>
    public const string AuthHost = "auth.contabo.com";

    /// <summary>
    /// The port of both, the HTTPS default.
    /// </summary>
    public const int Port = 443;

    /// <summary>
    /// The path of the token endpoint on <see cref="AuthHost"/>.
    /// </summary>
    public const string TokenPath = "/auth/realms/contabo/protocol/openid-connect/token";
}
