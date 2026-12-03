using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// A data centre as <c>GET /v1/data-centers</c> describes it; only the members the plugin reads.
/// </summary>
/// <param name="RegionSlug">The slug of its region, or <see langword="null"/>.</param>
/// <param name="RegionName">The name of its region, or <see langword="null"/>.</param>
/// <param name="Capabilities">What it hosts (<c>VPS</c>, <c>VDS</c>, <c>Object-Storage</c>, <c>Private-Networking</c>), or <see langword="null"/>.</param>
internal sealed record ContaboDataCenterWire(
    [property: JsonPropertyName("regionSlug")] string? RegionSlug,
    [property: JsonPropertyName("regionName")] string? RegionName,
    [property: JsonPropertyName("capabilities")] IReadOnlyList<string>? Capabilities);
