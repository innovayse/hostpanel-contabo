using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// A Contabo compute instance as the plugin needs it.
/// </summary>
/// <param name="Id">The platform's instance id, the provisioning reference.</param>
/// <param name="DisplayName">The display name, which the plugin sets to the name the host chose; empty when unset.</param>
/// <param name="Status">The status, or <see langword="null"/> when the platform wrote a word it does not document.</param>
/// <param name="ProductId">The product id, for example <c>V153</c>, which is the plan.</param>
/// <param name="Region">The region slug, for example <c>EU</c>.</param>
/// <param name="Ipv4">The primary IPv4 address, or <see langword="null"/> when none is assigned yet.</param>
/// <param name="Ipv6">The primary IPv6 address, or <see langword="null"/> when none is assigned yet.</param>
/// <param name="CpuCores">The number of processor cores, or <see langword="null"/> when the platform does not say.</param>
/// <param name="MemoryBytes">The memory in bytes, or <see langword="null"/> when the platform does not say.</param>
/// <param name="DiskBytes">The disk size in bytes, or <see langword="null"/> when the platform does not say.</param>
/// <param name="CancelDate">The day the contract ends after a cancellation, or <see langword="null"/> when it is not cancelled.</param>
public sealed record ContaboInstance(
    long Id,
    string DisplayName,
    ContaboInstanceStatus? Status,
    string ProductId,
    string Region,
    string? Ipv4,
    string? Ipv6,
    int? CpuCores,
    long? MemoryBytes,
    long? DiskBytes,
    DateOnly? CancelDate)
{
    /// <summary>
    /// Gets whether the contract of the instance has been cancelled.
    /// </summary>
    public bool IsCancelled => CancelDate is not null;
}
