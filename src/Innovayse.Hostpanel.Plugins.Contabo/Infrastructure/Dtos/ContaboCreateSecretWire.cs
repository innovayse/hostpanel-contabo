using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /v1/secrets</c>. <see cref="Value"/> is a secret: the record prints it masked.
/// </summary>
/// <param name="Name">The secret name.</param>
/// <param name="Value">The password or the public key; a secret.</param>
/// <param name="Type">The kind, <c>password</c> or <c>ssh</c>.</param>
internal sealed record ContaboCreateSecretWire(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("value")] string Value,
    [property: JsonPropertyName("type")] string Type)
{
    /// <summary>
    /// Describes the body without its value.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"ContaboCreateSecretWire {{ Name = {Name}, Value = ***, Type = {Type} }}";
    }
}
