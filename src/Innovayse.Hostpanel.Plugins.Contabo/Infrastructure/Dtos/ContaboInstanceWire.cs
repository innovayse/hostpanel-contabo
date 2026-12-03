using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// An instance as <c>GET /v1/compute/instances</c> and <c>GET /v1/compute/instances/{instanceId}</c> describe it; only
/// the members the plugin reads.
/// </summary>
/// <param name="InstanceId">The instance id.</param>
/// <param name="DisplayName">The display name, or <see langword="null"/>.</param>
/// <param name="ProductId">The product id, or <see langword="null"/>.</param>
/// <param name="Region">The region slug, or <see langword="null"/>.</param>
/// <param name="Status">The status word, or <see langword="null"/>.</param>
/// <param name="IpConfig">The addresses, or <see langword="null"/>.</param>
/// <param name="CpuCores">The processor cores, or <see langword="null"/>.</param>
/// <param name="RamMb">The memory in megabytes, or <see langword="null"/>.</param>
/// <param name="DiskMb">The disk in megabytes, or <see langword="null"/>.</param>
/// <param name="CancelDate">The day the contract ends as <c>yyyy-MM-dd</c>, or <see langword="null"/> or empty when it is not cancelled.</param>
internal sealed record ContaboInstanceWire(
    [property: JsonPropertyName("instanceId")] long InstanceId,
    [property: JsonPropertyName("displayName")] string? DisplayName,
    [property: JsonPropertyName("productId")] string? ProductId,
    [property: JsonPropertyName("region")] string? Region,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("ipConfig")] ContaboIpConfigWire? IpConfig,
    [property: JsonPropertyName("cpuCores")] int? CpuCores,
    [property: JsonPropertyName("ramMb")] double? RamMb,
    [property: JsonPropertyName("diskMb")] double? DiskMb,
    [property: JsonPropertyName("cancelDate")] string? CancelDate);
