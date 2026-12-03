using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// One address of the <c>ipConfig</c> of an instance (<c>v4</c> or <c>v6</c>); only the address itself is read.
/// </summary>
/// <param name="Ip">The address, or <see langword="null"/>.</param>
internal sealed record ContaboIpWire([property: JsonPropertyName("ip")] string? Ip);
