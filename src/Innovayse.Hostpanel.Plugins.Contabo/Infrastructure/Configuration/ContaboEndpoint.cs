using System.Security.Cryptography;
using System.Text;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;

/// <summary>
/// Where Contabo answers and the four credentials of an account. The API has one address,
/// <see cref="ContaboConnectionDefaults.ApiHost"/>, and the token endpoint another,
/// <see cref="ContaboConnectionDefaults.AuthHost"/>, both over HTTPS on port 443, and the plugin sends the credentials
/// nowhere else: a server record that names another host or port, or that is saved without SSL, gets no endpoint, so a
/// saved record can never steer a credential to a stranger or into clear text. The credentials go only into the form of
/// the token request, never into an address, and never appear in <see cref="ToString"/>.
/// </summary>
/// <remarks>
/// The server record carries them in its own fields, which the host stores encrypted: the OAuth2 client id in
/// <see cref="PanelServerConnection.AccountId"/>, the client secret in <see cref="PanelServerConnection.ApiToken"/>, the
/// API user in <see cref="PanelServerConnection.Username"/> and the API password in
/// <see cref="PanelServerConnection.Password"/>.
/// </remarks>
public sealed class ContaboEndpoint
{
    /// <summary>
    /// The separator between two query arguments.
    /// </summary>
    private const string ArgumentSeparator = "&";

    /// <summary>
    /// The separator between the name and the value of a query argument.
    /// </summary>
    private const string ValueSeparator = "=";

    /// <summary>
    /// The OAuth2 grant the API documents: the resource owner password grant.
    /// </summary>
    private const string GrantType = "password";

    /// <summary>
    /// The address of the API: the one host, HTTPS, the standard port.
    /// </summary>
    private static readonly Uri ApiAddress =
        new UriBuilder(Uri.UriSchemeHttps, ContaboConnectionDefaults.ApiHost, ContaboConnectionDefaults.Port).Uri;

    /// <summary>
    /// The address of the token endpoint.
    /// </summary>
    private static readonly Uri TokenEndpoint =
        new UriBuilder(Uri.UriSchemeHttps, ContaboConnectionDefaults.AuthHost, ContaboConnectionDefaults.Port)
        {
            Path = ContaboConnectionDefaults.TokenPath,
        }.Uri;

    /// <summary>
    /// The OAuth2 client id.
    /// </summary>
    private readonly string _clientId;

    /// <summary>
    /// The OAuth2 client secret.
    /// </summary>
    private readonly string _clientSecret;

    /// <summary>
    /// The API user, the e-mail address of the customer control panel login.
    /// </summary>
    private readonly string _user;

    /// <summary>
    /// The API password.
    /// </summary>
    private readonly string _password;

    /// <summary>
    /// Initializes the endpoint.
    /// </summary>
    /// <param name="clientId">The OAuth2 client id.</param>
    /// <param name="clientSecret">The OAuth2 client secret.</param>
    /// <param name="user">The API user.</param>
    /// <param name="password">The API password.</param>
    private ContaboEndpoint(string clientId, string clientSecret, string user, string password)
    {
        _clientId = clientId;
        _clientSecret = clientSecret;
        _user = user;
        _password = password;
        CacheKey = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\0', clientId, clientSecret, user, password))));
    }

    /// <summary>
    /// Gets the address of the API, ending at its root.
    /// </summary>
    public Uri BaseAddress => ApiAddress;

    /// <summary>
    /// Gets the address of the token endpoint.
    /// </summary>
    public Uri TokenAddress => TokenEndpoint;

    /// <summary>
    /// Gets the key a token of these credentials is cached under: a SHA-256 hash of all four, so the key reveals none of
    /// them and a changed credential never reuses a token of the old one.
    /// </summary>
    public string CacheKey { get; }

    /// <summary>
    /// Builds the endpoint of a server the host saved.
    /// </summary>
    /// <param name="server">The server record.</param>
    /// <returns>
    /// The endpoint, or <see langword="null"/> when a credential is missing or holds white space at an end or a control
    /// character, the server is not saved with SSL, or the host name or the port is not the API's.
    /// </returns>
    public static ContaboEndpoint? TryCreate(PanelServerConnection server)
    {
        if (!server.UseSsl || !IsApiServer(server))
        {
            return null;
        }

        if (!IsUsable(server.AccountId)
            || !IsUsable(server.ApiToken)
            || !IsUsable(server.Username)
            || !IsUsable(server.Password))
        {
            return null;
        }

        return new ContaboEndpoint(server.AccountId, server.ApiToken, server.Username, server.Password);
    }

    /// <summary>
    /// Builds the address of a call.
    /// </summary>
    /// <param name="path">The path below the root, such as <c>v1/compute/instances/42</c>.</param>
    /// <param name="query">The query arguments, holding every name and value in clear text.</param>
    /// <returns>The absolute address with the arguments escaped.</returns>
    public Uri Resolve(string path, IEnumerable<KeyValuePair<string, string>> query)
    {
        var text = string.Join(
            ArgumentSeparator,
            query.Select(pair => Uri.EscapeDataString(pair.Key) + ValueSeparator + Uri.EscapeDataString(pair.Value)));
        return new UriBuilder(BaseAddress) { Path = "/" + path, Query = text }.Uri;
    }

    /// <summary>
    /// Builds the form of the token request, the only place the credentials are written.
    /// </summary>
    /// <returns>The form; its content is secret.</returns>
    public FormUrlEncodedContent TokenForm()
    {
        return new FormUrlEncodedContent(
        [
            new KeyValuePair<string?, string?>("grant_type", GrantType),
            new KeyValuePair<string?, string?>("client_id", _clientId),
            new KeyValuePair<string?, string?>("client_secret", _clientSecret),
            new KeyValuePair<string?, string?>("username", _user),
            new KeyValuePair<string?, string?>("password", _password),
        ]);
    }

    /// <summary>
    /// Describes the endpoint without its credentials, so a log line or a failed assertion cannot leak them.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"ContaboEndpoint {{ BaseAddress = {BaseAddress}, Credentials = *** }}";
    }

    /// <summary>
    /// Tells whether a saved server names the API: its host name, and no port or the standard one.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns><see langword="true"/> when requests to the server would reach the API and nothing else.</returns>
    private static bool IsApiServer(PanelServerConnection server)
    {
        var isApiHost = string.Equals(server.Hostname, ContaboConnectionDefaults.ApiHost, StringComparison.OrdinalIgnoreCase);
        return isApiHost && (server.Port is null || server.Port == ContaboConnectionDefaults.Port);
    }

    /// <summary>
    /// Tells whether a credential can be sent: present, without white space at either end and without a control character.
    /// </summary>
    /// <param name="value">The credential.</param>
    /// <returns><see langword="true"/> for a usable credential.</returns>
    private static bool IsUsable([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? value)
    {
        return !string.IsNullOrEmpty(value) && value.Trim().Length == value.Length && !value.Any(char.IsControl);
    }
}
