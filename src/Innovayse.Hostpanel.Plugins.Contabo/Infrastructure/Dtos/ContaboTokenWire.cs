using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The answer of the OAuth2 token endpoint: the members of a standard OAuth2 token response the plugin reads.
/// </summary>
/// <param name="AccessToken">The bearer token; a secret. <see langword="null"/> when the answer has none.</param>
/// <param name="ExpiresIn">How many seconds the token is valid, or <see langword="null"/> when the answer does not say.</param>
internal sealed record ContaboTokenWire(
    [property: JsonPropertyName("access_token")] string? AccessToken,
    [property: JsonPropertyName("expires_in")] int? ExpiresIn)
{
    /// <summary>
    /// Describes the answer without the token.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"ContaboTokenWire {{ AccessToken = ***, ExpiresIn = {ExpiresIn} }}";
    }
}
