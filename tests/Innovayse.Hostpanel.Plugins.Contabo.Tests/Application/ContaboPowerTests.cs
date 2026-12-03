using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Application;

/// <summary>
/// Start, stop, restart, suspend and unsuspend.
/// </summary>
public sealed class ContaboPowerTests
{
    /// <summary>
    /// Starting a stopped instance sends one start, sees it running and answers Succeeded; every repeat answers
    /// AlreadyApplied and sends nothing more, as the SDK contract requires.
    /// </summary>
    [Fact]
    public async Task StartServer_Stopped_IsIdempotent()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add(status: "stopped");

        await VirtualServerContract.AssertStartIsIdempotentAsync(harness.Provider, ProviderHarness.On(instance), 3);

        Assert.Equal("running", instance.Status);
        Assert.Single(harness.Cloud.Requests, r => r.Path.EndsWith("/actions/start", StringComparison.Ordinal));
    }

    /// <summary>
    /// Stopping a running instance powers it off at once with the stop action; repeats answer AlreadyApplied.
    /// </summary>
    [Fact]
    public async Task StopServer_Running_IsIdempotent()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();

        await VirtualServerContract.AssertStopIsIdempotentAsync(harness.Provider, ProviderHarness.On(instance), 3);

        Assert.Equal("stopped", instance.Status);
        Assert.Single(harness.Cloud.Requests, r => r.Path.EndsWith("/actions/stop", StringComparison.Ordinal));
        Assert.DoesNotContain(harness.Cloud.Requests, r => r.Path.EndsWith("/actions/shutdown", StringComparison.Ordinal));
    }

    /// <summary>
    /// A stop the platform accepts but does not show within the wait answers Pending, after waiting on the clock only.
    /// </summary>
    [Fact]
    public async Task StopServer_StateDoesNotShow_AnswersPending()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.Override = request => request.Path.EndsWith("/actions/stop", StringComparison.Ordinal)
            ? FakeContabo.Json(HttpStatusCode.Created, ContaboSamples.ActionAnswer(instance.Id, "stop"))
            : null;

        var result = await harness.Provider.StopServerAsync(ProviderHarness.On(instance), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.True(harness.Clock.Pauses > 0);
    }

    /// <summary>
    /// Restarting a running instance sends one restart; a stopped instance is refused with Other.
    /// </summary>
    [Fact]
    public async Task RebootServer_RunningAndStopped_RestartsOrRefuses()
    {
        var harness = new ProviderHarness();
        var running = harness.Cloud.Add();
        var stopped = harness.Cloud.Add("db-0143", "stopped");

        var restarted = await harness.Provider.RebootServerAsync(ProviderHarness.On(running), CancellationToken.None);
        var refused = await harness.Provider.RebootServerAsync(ProviderHarness.On(stopped), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, restarted.Outcome);
        Assert.Equal(1, running.Restarts);
        Assert.Equal(PanelRefusalReason.Other, refused.Reason);
        Assert.Equal(0, stopped.Restarts);
    }

    /// <summary>
    /// A suspend marks the instance and stops it; repeats answer AlreadyApplied, as the SDK contract requires.
    /// </summary>
    [Fact]
    public async Task SuspendServer_Running_IsIdempotentAndStops()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        var context = new PanelSuspendContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "overdue");

        await VirtualServerContract.AssertSuspendIsIdempotentAsync(harness.Provider, context, 3);

        Assert.Equal("stopped", instance.Status);
        Assert.True(await harness.IsSuspendedAsync(instance));
    }

    /// <summary>
    /// A suspended instance is not started: the start is refused with AccessDenied and nothing is sent.
    /// </summary>
    [Fact]
    public async Task StartServer_Suspended_IsRefusedWithAccessDenied()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add(status: "stopped");
        await harness.SuspendAsync(instance);

        await VirtualServerContract.AssertSuspendedServerIsNotStartedAsync(harness.Provider, ProviderHarness.On(instance));

        Assert.Equal("stopped", instance.Status);
        Assert.DoesNotContain(harness.Cloud.Requests, r => r.Path.EndsWith("/actions/start", StringComparison.Ordinal));
    }

    /// <summary>
    /// An unsuspend clears the mark and does not start the instance; repeats answer AlreadyApplied.
    /// </summary>
    [Fact]
    public async Task UnsuspendServer_Suspended_IsIdempotentAndDoesNotStart()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add(status: "stopped");
        await harness.SuspendAsync(instance);

        await VirtualServerContract.AssertUnsuspendIsIdempotentAsync(harness.Provider, ProviderHarness.On(instance), 3);

        Assert.False(await harness.IsSuspendedAsync(instance));
        Assert.Equal("stopped", instance.Status);
    }

    /// <summary>
    /// An instance still being installed cannot be switched yet: the call throws so the host retries later.
    /// </summary>
    [Fact]
    public async Task StartServer_Installing_ThrowsUnsettled()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add(status: "installing");

        var exception = await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.StartServerAsync(ProviderHarness.On(instance), CancellationToken.None));

        Assert.Equal(ContaboApiFailureKind.Unsettled, exception.Kind);
    }
}
