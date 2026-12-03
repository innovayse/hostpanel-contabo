using System.Net.Http.Headers;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure;

/// <summary>
/// An OAuth2 access token of one account and the moment it stops being used. The value is a secret: it goes only into
/// the authorization header and never appears in <see cref="ToString"/>.
/// </summary>
internal sealed class ContaboAccessToken
{
    /// <summary>
    /// The scheme of the authorization header.
    /// </summary>
    private const string BearerScheme = "Bearer";

    /// <summary>
    /// The token.
    /// </summary>
    private readonly string _value;

    /// <summary>
    /// Initializes the token.
    /// </summary>
    /// <param name="value">The token.</param>
    /// <param name="usableUntil">The moment after which the token is not used again.</param>
    public ContaboAccessToken(string value, DateTimeOffset usableUntil)
    {
        _value = value;
        UsableUntil = usableUntil;
    }

    /// <summary>
    /// Gets the moment after which the token is not used again.
    /// </summary>
    public DateTimeOffset UsableUntil { get; }

    /// <summary>
    /// Builds the authorization header of a request.
    /// </summary>
    /// <returns>The bearer header; its value is a secret.</returns>
    public AuthenticationHeaderValue Authorization()
    {
        return new AuthenticationHeaderValue(BearerScheme, _value);
    }

    /// <summary>
    /// Describes the token without its value.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"ContaboAccessToken {{ Value = ***, UsableUntil = {UsableUntil:O} }}";
    }
}
