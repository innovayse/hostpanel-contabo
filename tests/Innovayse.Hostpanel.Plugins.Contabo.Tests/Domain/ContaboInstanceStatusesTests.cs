using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Domain;

/// <summary>
/// The status words of an instance, read by their exact names.
/// </summary>
public sealed class ContaboInstanceStatusesTests
{
    /// <summary>
    /// Every documented word is read; a word in another case, a number or an unknown word is not.
    /// </summary>
    [Fact]
    public void Parse_Words_AreReadExactly()
    {
        var words = new[]
        {
            "provisioning", "uninstalled", "running", "stopped", "error", "installing", "unknown", "manual_provisioning",
            "product_not_available", "verification_required", "rescue", "pending_payment", "other", "reset_password",
        };

        Assert.Equal(words.Length, words.Select(ContaboInstanceStatuses.Parse).OfType<ContaboInstanceStatus>().Distinct().Count());
        Assert.Null(ContaboInstanceStatuses.Parse("Running"));
        Assert.Null(ContaboInstanceStatuses.Parse("3"));
        Assert.Null(ContaboInstanceStatuses.Parse("running,stopped"));
        Assert.Null(ContaboInstanceStatuses.Parse(null));
    }

    /// <summary>
    /// The power state the host shows follows the status and the suspended mark.
    /// </summary>
    [Fact]
    public void ToPowerState_Statuses_MapToStates()
    {
        Assert.Equal(VirtualServerPowerState.Running, ContaboInstanceStatuses.ToPowerState(ContaboInstanceStatus.Rescue, false));
        Assert.Equal(VirtualServerPowerState.Stopped, ContaboInstanceStatuses.ToPowerState(ContaboInstanceStatus.Stopped, false));
        Assert.Equal(VirtualServerPowerState.Suspended, ContaboInstanceStatuses.ToPowerState(ContaboInstanceStatus.Stopped, true));
        Assert.Equal(VirtualServerPowerState.Provisioning, ContaboInstanceStatuses.ToPowerState(ContaboInstanceStatus.Installing, false));
        Assert.Null(ContaboInstanceStatuses.ToPowerState(ContaboInstanceStatus.Error, false));
        Assert.Null(ContaboInstanceStatuses.ToPowerState(null, false));
    }
}
