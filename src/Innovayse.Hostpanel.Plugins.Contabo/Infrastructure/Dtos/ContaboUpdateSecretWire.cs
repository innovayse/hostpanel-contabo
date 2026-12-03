using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The body of <c>PATCH /v1/secrets/{secretId}</c>: only the value changes. The record prints it masked.
/// </summary>
/// <param name="Value">The new password or public key; a secret.</param>
internal sealed record ContaboUpdateSecretWire([property: JsonPropertyName("value")] string Value)
{
    /// <summary>
    /// Describes the body without its value.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "ContaboUpdateSecretWire { Value = *** }";
    }
}
