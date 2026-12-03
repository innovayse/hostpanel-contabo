using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Application;

/// <summary>
/// Terminate, rebuild, plan change and root password reset.
/// </summary>
public sealed class ContaboLifecycleTests
{
    /// <summary>
    /// A terminate cancels the contract (Contabo removes the instance at the end of the period), stops the instance
    /// and removes the stored secrets of the service; repeats answer AlreadyApplied and cancel nothing more.
    /// </summary>
    [Fact]
    public async Task TerminateServer_Running_CancelsOnceStopsAndRemovesSecrets()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.AddSecret(ContaboSecretNames.RootPassword(ProviderHarness.ServiceId));
        harness.Cloud.AddSecret(ContaboSecretNames.SshKey(ProviderHarness.ServiceId), "ssh", ProviderHarness.SampleKey);
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "cancelled");

        var first = await VirtualServerContract.AssertTerminateIsIdempotentAsync(harness.Provider, context, 3);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Single(harness.Cloud.Requests, r => r.Path.EndsWith("/cancel", StringComparison.Ordinal));
        Assert.Equal("2027-01-31", instance.CancelDate);
        Assert.Equal("stopped", instance.Status);
        Assert.Empty(harness.Cloud.Secrets);
        Assert.Contains(harness.Cloud.Instances.Values, i => i.Id == instance.Id);
    }

    /// <summary>
    /// The scheduled terminate stops the instance, cancels the contract once and answers its end date; repeats answer
    /// AlreadyApplied with the same date and cancel nothing more.
    /// </summary>
    [Fact]
    public async Task TerminateOrScheduleServer_Running_StopsCancelsOnceAndAnswersTheDate()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "cancelled");

        var termination = await VirtualServerContract.AssertScheduledTerminateIsIdempotentAsync(harness.Provider, context, 3);

        Assert.Equal(new DateTimeOffset(2027, 1, 31, 0, 0, 0, TimeSpan.Zero), termination.RemovalScheduledAt);
        Assert.Single(harness.Cloud.Requests, r => r.Path.EndsWith("/cancel", StringComparison.Ordinal));
        Assert.Equal("stopped", instance.Status);
    }

    /// <summary>
    /// The first scheduled terminate answers Succeeded with the date, and an instance that already has a cancel date
    /// answers AlreadyApplied with that date and is not cancelled again.
    /// </summary>
    [Fact]
    public async Task TerminateOrScheduleServer_FirstCallSucceedsAndAlreadyCancelledIsAlreadyApplied()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "cancelled");

        var first = await harness.Provider.TerminateOrScheduleServerAsync(context, CancellationToken.None);
        var repeat = await harness.Provider.TerminateOrScheduleServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Equal(first.Value, repeat.Value);
        Assert.Single(harness.Cloud.Requests, r => r.Path.EndsWith("/cancel", StringComparison.Ordinal));
    }

    /// <summary>
    /// A scheduled terminate of an instance the platform does not hold answers AlreadyApplied with no date.
    /// </summary>
    [Fact]
    public async Task TerminateOrScheduleServer_Missing_IsAlreadyAppliedAndRemoved()
    {
        var harness = new ProviderHarness();
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.OnUnknown().Service, "cancelled");

        var result = await harness.Provider.TerminateOrScheduleServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(VirtualServerTermination.Removed, result.Value);
        Assert.DoesNotContain(harness.Cloud.Requests, r => r.Path.EndsWith("/cancel", StringComparison.Ordinal));
    }

    /// <summary>
    /// A refusal of the cancellation is Refused with the reason of the platform's answer, and no date is promised.
    /// </summary>
    [Fact]
    public async Task TerminateOrScheduleServer_CancelRefused_IsRefused()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.Override = request => request.Path.EndsWith("/cancel", StringComparison.Ordinal)
            ? FakeContabo.Error(HttpStatusCode.PaymentRequired, "Contract cannot be cancelled")
            : null;
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "cancelled");

        var result = await harness.Provider.TerminateOrScheduleServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Null(result.Value);
        Assert.Null(instance.CancelDate);
    }

    /// <summary>
    /// The date-only <c>cancelDate</c> of the answer (<c>format: date</c>) becomes the start of that day in UTC, with a
    /// zero offset, whatever the time zone of the host.
    /// </summary>
    [Fact]
    public async Task TerminateOrScheduleServer_DateOnlyAnswer_IsStartOfThatDayInUtc()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.Override = request => request.Path.EndsWith("/cancel", StringComparison.Ordinal)
            ? FakeContabo.Json(HttpStatusCode.Created, ContaboSamples.CancelAnswer(instance.Id, "2027-02-28"))
            : null;
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "cancelled");

        var result = await harness.Provider.TerminateOrScheduleServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var removal = Assert.IsType<DateTimeOffset>(result.Value!.RemovalScheduledAt);
        Assert.Equal(new DateTimeOffset(2027, 2, 28, 0, 0, 0, TimeSpan.Zero), removal);
        Assert.Equal(TimeSpan.Zero, removal.Offset);
    }

    /// <summary>
    /// A cancellation answer whose <c>cancelDate</c> is missing, empty or not the documented <c>yyyy-MM-dd</c> is an
    /// unexpected answer, never a guessed date.
    /// </summary>
    /// <param name="cancelDate">The value of the field.</param>
    [Theory]
    [InlineData("")]
    [InlineData("not-a-date")]
    [InlineData("15-8-2021")]
    [InlineData("2027-01-31T00:00:00.000Z")]
    [InlineData("2027-13-01")]
    public async Task TerminateOrScheduleServer_MalformedOrMissingDate_IsUnexpected(string cancelDate)
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.Override = request => request.Path.EndsWith("/cancel", StringComparison.Ordinal)
            ? FakeContabo.Json(HttpStatusCode.Created, ContaboSamples.CancelAnswer(instance.Id, cancelDate))
            : null;
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "cancelled");

        var exception = await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.TerminateOrScheduleServerAsync(context, CancellationToken.None));

        Assert.Equal(ContaboApiFailureKind.Unexpected, exception.Kind);
    }

    /// <summary>
    /// A cancellation answer without the <c>cancelDate</c> field is an unexpected answer.
    /// </summary>
    [Fact]
    public async Task TerminateOrScheduleServer_AnswerWithoutDate_IsUnexpected()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.Override = request => request.Path.EndsWith("/cancel", StringComparison.Ordinal)
            ? FakeContabo.Json(HttpStatusCode.Created, $$$"""{"data":[{"tenantId":"DE","customerId":"54321","instanceId":{{{instance.Id}}} }],"_links":{"self":"/v1/compute/instances/{{{instance.Id}}}/cancel"}}""")
            : null;
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "cancelled");

        var exception = await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.TerminateOrScheduleServerAsync(context, CancellationToken.None));

        Assert.Equal(ContaboApiFailureKind.Unexpected, exception.Kind);
    }

    /// <summary>
    /// Terminating an instance that is already gone is a success (AlreadyApplied), never NotFound.
    /// </summary>
    [Fact]
    public async Task TerminateServer_Missing_IsAlreadyApplied()
    {
        var harness = new ProviderHarness();
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.OnUnknown().Service, "cancelled");

        var result = await harness.Provider.TerminateServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.DoesNotContain(harness.Cloud.Requests, r => r.Path.EndsWith("/cancel", StringComparison.Ordinal));
    }

    /// <summary>
    /// A 404 without the platform's own error body (a proxy's) is not taken for a missing instance: the terminate throws.
    /// </summary>
    [Fact]
    public async Task TerminateServer_ProxyNotFound_Throws()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.Override = request => request.Path == "/v1/compute/instances/" + instance.Id
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : null;
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.On(instance).Service, "cancelled");

        await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.TerminateServerAsync(context, CancellationToken.None));
        Assert.Null(instance.CancelDate);
    }

    /// <summary>
    /// Every operation on an instance the platform does not hold answers as the SDK contract requires: NotFound, and
    /// AlreadyApplied for the terminate.
    /// </summary>
    [Fact]
    public async Task Operations_UnknownServer_AnswerNotFound()
    {
        var harness = new ProviderHarness();

        await VirtualServerContract.AssertUnknownServerIsNotFoundAsync(
            harness.Provider,
            ProviderHarness.OnUnknown(),
            new PanelPackage("V153"),
            FakeContabo.UbuntuImage);
    }

    /// <summary>
    /// A rebuild reinstalls from the image with the host's password through the stored secret, and answers no generated
    /// password because the requested one is applied.
    /// </summary>
    [Fact]
    public async Task RebuildServer_KnownImage_ReinstallsWithTheRequestedPassword()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        var context = new VirtualServerRebuildContext(
            ProviderHarness.Server(),
            ProviderHarness.On(instance).Service,
            FakeContabo.WindowsImage,
            ProviderHarness.SamplePassword);

        var result = await harness.Provider.RebuildServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Null(result.Value?.GeneratedPassword);
        Assert.Equal(1, instance.Reinstalls);
        Assert.Equal(FakeContabo.WindowsImage, instance.ImageId);
        Assert.Equal("administrator", instance.DefaultUser);
        Assert.Equal(ProviderHarness.SamplePassword, harness.Cloud.Secrets[instance.RootPasswordSecret ?? 0].Value);
    }

    /// <summary>
    /// A rebuild from an image the platform does not have is refused with ImageUnknown and erases nothing.
    /// </summary>
    [Fact]
    public async Task RebuildServer_UnknownImage_IsImageUnknown()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        var context = new VirtualServerRebuildContext(
            ProviderHarness.Server(),
            ProviderHarness.On(instance).Service,
            "00000000-0000-4000-8000-000000000001",
            ProviderHarness.SamplePassword);

        var result = await harness.Provider.RebuildServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.ImageUnknown, result.Reason);
        Assert.Equal(0, instance.Reinstalls);
    }

    /// <summary>
    /// A rebuild of a suspended instance is refused with AccessDenied and erases nothing.
    /// </summary>
    [Fact]
    public async Task RebuildServer_Suspended_IsAccessDenied()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add(status: "stopped");
        await harness.SuspendAsync(instance);
        var context = new VirtualServerRebuildContext(
            ProviderHarness.Server(),
            ProviderHarness.On(instance).Service,
            FakeContabo.UbuntuImage,
            ProviderHarness.SamplePassword);

        var result = await harness.Provider.RebuildServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Equal(0, instance.Reinstalls);
    }

    /// <summary>
    /// A root password reset stores the new password and sends the reset with its secret id.
    /// </summary>
    [Fact]
    public async Task ResetRootPassword_Known_SetsThePassword()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        var context = new PanelChangePasswordContext(
            ProviderHarness.Server(),
            ProviderHarness.On(instance).Service,
            "New-pass-5521!");

        var result = await harness.Provider.ResetRootPasswordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Null(result.Value?.GeneratedPassword);
        Assert.Equal(1, instance.PasswordResets);
        Assert.Equal("New-pass-5521!", harness.Cloud.Secrets[instance.RootPasswordSecret ?? 0].Value);
        Assert.DoesNotContain("New-pass-5521!", harness.Everything(result, result.Value), StringComparison.Ordinal);
    }

    /// <summary>
    /// The current plan is AlreadyApplied; another plan is NotSupported, because the API has no call that submits an
    /// upgrade.
    /// </summary>
    [Fact]
    public async Task ChangePlan_CurrentAndOther_AlreadyAppliedOrNotSupported()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        var service = ProviderHarness.On(instance).Service;

        var same = await harness.Provider.ChangePlanAsync(
            new PanelChangePackageContext(ProviderHarness.Server(), service, new PanelPackage("V153")),
            CancellationToken.None);
        var other = await harness.Provider.ChangePlanAsync(
            new PanelChangePackageContext(ProviderHarness.Server(), service, new PanelPackage("V154")),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, same.Outcome);
        Assert.Equal(PanelOperationOutcome.NotSupported, other.Outcome);
    }
}
