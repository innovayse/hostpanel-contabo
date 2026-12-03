using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// Start, stop, restart, suspend and unsuspend. Each reads the instance first, so a repeat finds the state the first call
/// reached and answers <c>AlreadyApplied</c>. Contabo has no suspension of its own: a suspend sets the suspended mark in
/// the plugin store and stops the instance, and a start, a restart, a rebuild and a password reset are refused while the
/// mark is set. An instance that is still being set up, or that the platform reports in an error state, cannot be
/// switched yet and is thrown as <see cref="ContaboApiFailureKind.Unsettled"/>, so the host retries later.
/// </summary>
internal sealed class ContaboPowerOperations
{
    /// <summary>
    /// Structured logger.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// The marks of the instances, in the host's plugin store.
    /// </summary>
    private readonly IContaboMarks _marks;

    /// <summary>
    /// The bounded wait for a power state to show.
    /// </summary>
    private readonly ContaboStateWait _wait;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    /// <param name="marks">The marks of the instances.</param>
    /// <param name="wait">The bounded wait for a power state to show.</param>
    public ContaboPowerOperations(ILogger logger, IContaboMarks marks, ContaboStateWait wait)
    {
        _logger = logger;
        _marks = marks;
        _wait = wait;
    }

    /// <summary>
    /// Powers an instance on.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer for the host.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown or the instance cannot be switched yet.</exception>
    public async Task<PanelActionResult> StartAsync(IContaboApi api, PanelService service, CancellationToken ct)
    {
        if (ContaboReferences.Parse(service.ProvisioningRef) is not { } id)
        {
            return PanelActionResult.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Action(failure);
        }

        if (await _marks.IsSetAsync(id, ContaboMark.Suspended, ct))
        {
            return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
        }

        var status = read.Value.Status;
        if (ContaboInstanceStatuses.IsPoweredOn(status))
        {
            return PanelActionResult.AlreadyDone();
        }

        RequireSettled(status, ContaboInstanceStatus.Stopped);
        return await SwitchAsync(api, id, ContaboPowerAction.Start, ct);
    }

    /// <summary>
    /// Powers an instance off.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer for the host.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown or the instance cannot be switched yet.</exception>
    public async Task<PanelActionResult> StopAsync(IContaboApi api, PanelService service, CancellationToken ct)
    {
        if (ContaboReferences.Parse(service.ProvisioningRef) is not { } id)
        {
            return PanelActionResult.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Action(failure);
        }

        return await StopReadAsync(api, read.Value, ct);
    }

    /// <summary>
    /// Restarts an instance that is powered on.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer for the host; a stopped instance is refused with <see cref="PanelRefusalReason.Other"/>.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown or the instance cannot be switched yet.</exception>
    public async Task<PanelActionResult> RebootAsync(IContaboApi api, PanelService service, CancellationToken ct)
    {
        if (ContaboReferences.Parse(service.ProvisioningRef) is not { } id)
        {
            return PanelActionResult.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Action(failure);
        }

        if (await _marks.IsSetAsync(id, ContaboMark.Suspended, ct))
        {
            return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
        }

        var status = read.Value.Status;
        if (status == ContaboInstanceStatus.Stopped)
        {
            return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        RequirePoweredOn(status);
        var sent = await api.PowerAsync(id, ContaboPowerAction.Restart, ct);
        return sent.Failure is { } refused ? ContaboOutcomes.Action(refused) : PanelActionResult.Done();
    }

    /// <summary>
    /// Suspends an instance: sets the suspended mark first, so a start that runs meanwhile is already refused, then stops it.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer for the host.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown or the instance cannot be switched yet.</exception>
    public async Task<PanelActionResult> SuspendAsync(IContaboApi api, PanelService service, CancellationToken ct)
    {
        if (ContaboReferences.Parse(service.ProvisioningRef) is not { } id)
        {
            return PanelActionResult.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Action(failure);
        }

        var wasSuspended = await _marks.IsSetAsync(id, ContaboMark.Suspended, ct);
        await _marks.SetAsync(id, ContaboMark.Suspended, true, ct);
        var stopped = await StopReadAsync(api, read.Value, ct);
        if (stopped.Outcome != PanelOperationOutcome.AlreadyApplied)
        {
            return stopped;
        }

        return wasSuspended ? PanelActionResult.AlreadyDone() : PanelActionResult.Done();
    }

    /// <summary>
    /// Lifts a suspension. It does not power the instance on.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer for the host.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<PanelActionResult> UnsuspendAsync(IContaboApi api, PanelService service, CancellationToken ct)
    {
        if (ContaboReferences.Parse(service.ProvisioningRef) is not { } id)
        {
            return PanelActionResult.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Action(failure);
        }

        if (!await _marks.IsSetAsync(id, ContaboMark.Suspended, ct))
        {
            return PanelActionResult.AlreadyDone();
        }

        await _marks.SetAsync(id, ContaboMark.Suspended, false, ct);
        return PanelActionResult.Done();
    }

    /// <summary>
    /// Throws when an instance is neither in the expected state nor powered on, because it is still being set up or the
    /// platform reports a state the plugin cannot act on.
    /// </summary>
    /// <param name="status">The status read.</param>
    /// <param name="expected">The state the operation starts from.</param>
    /// <exception cref="ContaboApiException">The instance is in another state.</exception>
    private static void RequireSettled(ContaboInstanceStatus? status, ContaboInstanceStatus expected)
    {
        if (status != expected)
        {
            throw new ContaboApiException(
                ContaboApiFailureKind.Unsettled,
                "the instance is not in a state its power can be switched from yet");
        }
    }

    /// <summary>
    /// Throws when an instance is not powered on.
    /// </summary>
    /// <param name="status">The status read.</param>
    /// <exception cref="ContaboApiException">The instance is not powered on.</exception>
    private static void RequirePoweredOn(ContaboInstanceStatus? status)
    {
        if (!ContaboInstanceStatuses.IsPoweredOn(status))
        {
            throw new ContaboApiException(
                ContaboApiFailureKind.Unsettled,
                "the instance is not in a state its power can be switched from yet");
        }
    }

    /// <summary>
    /// Stops an instance that has just been read.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="instance">The instance as read.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer for the host.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown or the instance cannot be switched yet.</exception>
    private async Task<PanelActionResult> StopReadAsync(IContaboApi api, ContaboInstance instance, CancellationToken ct)
    {
        if (instance.Status == ContaboInstanceStatus.Stopped)
        {
            return PanelActionResult.AlreadyDone();
        }

        RequirePoweredOn(instance.Status);
        return await SwitchAsync(api, instance.Id, ContaboPowerAction.Stop, ct);
    }

    /// <summary>
    /// Sends a start or a stop and waits for the state to show.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="id">The instance id.</param>
    /// <param name="action">The action, <see cref="ContaboPowerAction.Start"/> or <see cref="ContaboPowerAction.Stop"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> when the state showed, <c>Pending</c> when it had not by the end of the wait, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    private async Task<PanelActionResult> SwitchAsync(
        IContaboApi api,
        long id,
        ContaboPowerAction action,
        CancellationToken ct)
    {
        var sent = await api.PowerAsync(id, action, ct);
        if (sent.Failure is { } failure)
        {
            return ContaboOutcomes.Action(failure);
        }

        var wanted = action == ContaboPowerAction.Start ? ContaboInstanceStatus.Running : ContaboInstanceStatus.Stopped;
        if (await _wait.UntilAsync(api, id, instance => instance.Status == wanted, ct))
        {
            return PanelActionResult.Done();
        }

        _logger.LogInformation(
            "Contabo instance {InstanceId} has not shown the {Action} yet; the host will repeat the call.",
            id,
            action);
        return PanelActionResult.Pending();
    }
}
