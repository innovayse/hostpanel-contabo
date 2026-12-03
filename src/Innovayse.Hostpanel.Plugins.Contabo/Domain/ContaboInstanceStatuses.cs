using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// Reads the status word of an instance by its exact name and says what it means for the host. A word the API does not
/// document is unknown, never guessed.
/// </summary>
public static class ContaboInstanceStatuses
{
    /// <summary>
    /// Reads a status word.
    /// </summary>
    /// <param name="word">The word as the platform wrote it, or <see langword="null"/>.</param>
    /// <returns>The status, or <see langword="null"/> for a missing or undocumented word.</returns>
    public static ContaboInstanceStatus? Parse(string? word)
    {
        return word switch
        {
            "provisioning" => ContaboInstanceStatus.Provisioning,
            "uninstalled" => ContaboInstanceStatus.Uninstalled,
            "running" => ContaboInstanceStatus.Running,
            "stopped" => ContaboInstanceStatus.Stopped,
            "error" => ContaboInstanceStatus.Error,
            "installing" => ContaboInstanceStatus.Installing,
            "unknown" => ContaboInstanceStatus.Unknown,
            "manual_provisioning" => ContaboInstanceStatus.ManualProvisioning,
            "product_not_available" => ContaboInstanceStatus.ProductNotAvailable,
            "verification_required" => ContaboInstanceStatus.VerificationRequired,
            "rescue" => ContaboInstanceStatus.Rescue,
            "pending_payment" => ContaboInstanceStatus.PendingPayment,
            "other" => ContaboInstanceStatus.Other,
            "reset_password" => ContaboInstanceStatus.ResetPassword,
            _ => null,
        };
    }

    /// <summary>
    /// Tells whether an instance is powered on: running, or running the rescue system.
    /// </summary>
    /// <param name="status">The status, or <see langword="null"/> when it is unknown.</param>
    /// <returns><see langword="true"/> for <c>running</c> and <c>rescue</c>.</returns>
    public static bool IsPoweredOn(ContaboInstanceStatus? status)
    {
        return status is ContaboInstanceStatus.Running or ContaboInstanceStatus.Rescue;
    }

    /// <summary>
    /// Tells whether an order is still being set up, so the instance has no usable state yet.
    /// </summary>
    /// <param name="status">The status, or <see langword="null"/> when it is unknown.</param>
    /// <returns><see langword="true"/> for the provisioning, installing and password reset states.</returns>
    public static bool IsBeingSetUp(ContaboInstanceStatus? status)
    {
        return status is ContaboInstanceStatus.Provisioning
            or ContaboInstanceStatus.ManualProvisioning
            or ContaboInstanceStatus.Installing
            or ContaboInstanceStatus.ResetPassword;
    }

    /// <summary>
    /// Translates a status into the power state the host shows.
    /// </summary>
    /// <param name="status">The status, or <see langword="null"/> when it is unknown.</param>
    /// <param name="suspended">Whether the host suspended the instance.</param>
    /// <returns>The power state, or <see langword="null"/> when the status says nothing about power.</returns>
    public static VirtualServerPowerState? ToPowerState(ContaboInstanceStatus? status, bool suspended)
    {
        if (suspended && status == ContaboInstanceStatus.Stopped)
        {
            return VirtualServerPowerState.Suspended;
        }

        if (IsPoweredOn(status))
        {
            return VirtualServerPowerState.Running;
        }

        if (IsBeingSetUp(status))
        {
            return VirtualServerPowerState.Provisioning;
        }

        return status == ContaboInstanceStatus.Stopped ? VirtualServerPowerState.Stopped : null;
    }
}
