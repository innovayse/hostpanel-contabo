using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// A secret as the secrets listing and the answer of a create describe it. Only the id and the name are mapped: the value
/// a single read would carry is never read.
/// </summary>
/// <param name="SecretId">The secret id.</param>
/// <param name="Name">The secret name, or <see langword="null"/>.</param>
internal sealed record ContaboSecretWire(
    [property: JsonPropertyName("secretId")] long SecretId,
    [property: JsonPropertyName("name")] string? Name);
