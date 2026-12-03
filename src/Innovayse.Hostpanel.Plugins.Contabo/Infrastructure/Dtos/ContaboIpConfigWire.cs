using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The <c>ipConfig</c> of an instance.
/// </summary>
/// <param name="V4">The primary IPv4 configuration, or <see langword="null"/>.</param>
/// <param name="V6">The primary IPv6 configuration, or <see langword="null"/>.</param>
internal sealed record ContaboIpConfigWire(
    [property: JsonPropertyName("v4")] ContaboIpWire? V4,
    [property: JsonPropertyName("v6")] ContaboIpWire? V6);
