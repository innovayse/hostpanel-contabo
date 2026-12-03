using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// An image as <c>GET /v1/compute/images</c> and <c>GET /v1/compute/images/{imageId}</c> describe it; only the members
/// the plugin reads.
/// </summary>
/// <param name="ImageId">The image id, or <see langword="null"/>.</param>
/// <param name="Name">The display name, or <see langword="null"/>.</param>
/// <param name="OsType">The operating system type, or <see langword="null"/>.</param>
internal sealed record ContaboImageWire(
    [property: JsonPropertyName("imageId")] string? ImageId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("osType")] string? OsType);
