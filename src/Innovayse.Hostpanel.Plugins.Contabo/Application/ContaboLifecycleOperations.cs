using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// Create, terminate, rebuild, change plan and root password reset.
/// </summary>
/// <remarks>
/// A create is a paid order. It is keyed on the display name the host chose and stored before the first call: the plugin
/// looks the name up first, and an instance that holds it is the earlier attempt, answered <c>AlreadyApplied</c> without
/// a second order. Contabo applies the root password the host sent (through a stored secret), so no password is ever
/// generated or lost. A terminate cancels the contract: Contabo instances are monthly contracts with no immediate
/// deletion in the API, so the instance stays, and is billed, until the end of its contract period, when Contabo removes
/// it. The plugin stops it at once and answers the date of the removal.
/// </remarks>
internal sealed class ContaboLifecycleOperations
{
    /// <summary>
    /// Structured logger; it never receives a password, a key or a name the client chose.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// The marks of the instances, in the host's plugin store.
    /// </summary>
    private readonly IContaboMarks _marks;

    /// <summary>
    /// The secrets of the services, in the Contabo secrets store.
    /// </summary>
    private readonly ContaboSecretStore _secrets;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    /// <param name="marks">The marks of the instances.</param>
    /// <param name="secrets">The secrets of the services.</param>
    public ContaboLifecycleOperations(ILogger logger, IContaboMarks marks, ContaboSecretStore secrets)
    {
        _logger = logger;
        _marks = marks;
        _secrets = secrets;
    }

    /// <summary>
    /// Orders an instance, or finds the one an earlier attempt ordered.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="context">The create the host sent.</param>
    /// <param name="region">The region from the settings, used when the host chose no location; <see langword="null"/> when unset.</param>
    /// <param name="period">The period setting as written; <see langword="null"/> when unset.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The instance, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> CreateAsync(
        IContaboApi api,
        VirtualServerCreateContext context,
        string? region,
        string? period,
        CancellationToken ct)
    {
        if (Check(context, region, period) is { } invalid)
        {
            return ValueResult<VirtualServerInstance, PanelRefusalReason>.Refused(invalid);
        }

        var chosenRegion = context.LocationId ?? region ?? ContaboRegions.Default;
        if (context.LocationId is not null && await IsListedAsync(api, context.LocationId, ct) is not true)
        {
            return ValueResult<VirtualServerInstance, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
        }

        var existing = await api.FindInstancesAsync(context.Name, ct);
        if (existing.Failure is { } lookupFailure)
        {
            return ContaboOutcomes.Value<VirtualServerInstance>(lookupFailure);
        }

        if (existing.Value.MinBy(instance => instance.Id) is { } earlier)
        {
            _logger.LogInformation(
                "Contabo instance {InstanceId} already holds the name of service {ServiceId}; nothing is ordered.",
                earlier.Id,
                context.Service.ServiceId);
            return ValueResult<VirtualServerInstance, PanelRefusalReason>.AlreadyDone(ToVirtualServer(earlier));
        }

        var image = await api.GetImageAsync(context.ImageId, ct);
        if (image.Failure is { } imageFailure)
        {
            return imageFailure == ContaboFailure.NotFound
                ? ValueResult<VirtualServerInstance, PanelRefusalReason>.Refused(PanelRefusalReason.ImageUnknown)
                : ContaboOutcomes.Value<VirtualServerInstance>(imageFailure);
        }

        var installation = await InstallationAsync(
            api,
            context.Service.ServiceId,
            image.Value,
            context.RootPassword,
            context.SshPublicKey,
            ct);
        if (installation.Failure is not null)
        {
            return ValueResult<VirtualServerInstance, PanelRefusalReason>.Refused(installation.Refusal);
        }

        var order = new ContaboNewInstance(
            installation.Value,
            context.Plan.Name,
            chosenRegion,
            ContaboPeriods.Parse(period) ?? ContaboPeriods.Default,
            context.Name);
        var created = await api.CreateInstanceAsync(order, ct);
        if (created.Failure is { } orderFailure)
        {
            _logger.LogWarning(
                "Contabo refused the order for service {ServiceId} ({Failure}).",
                context.Service.ServiceId,
                orderFailure);

            // A final refusal means no instance exists, so the root password and key stored for it would stay in the
            // vendor's secrets store with nothing to remove them: terminate never finds an instance to clean up for.
            return await RemoveSecretsAsync(
                api,
                context.Service.ServiceId,
                ContaboOutcomes.Value<VirtualServerInstance>(orderFailure),
                ct);
        }

        var id = created.Value.Value;
        _logger.LogInformation(
            "Contabo ordered instance {InstanceId} for service {ServiceId}.",
            id,
            context.Service.ServiceId);

        // The answer of the order carries no address; the instance is read once for the addresses it already has. A read
        // that finds nothing yet is not an error: the host reads the addresses again later.
        var read = await api.GetInstanceAsync(id, ct);
        var instance = read.Failure is null
            ? ToVirtualServer(read.Value)
            : new VirtualServerInstance(ContaboReferences.Format(id), null, null, null);
        return ValueResult<VirtualServerInstance, PanelRefusalReason>.Done(instance);
    }

    /// <summary>
    /// Stops an instance and cancels its contract, once: Contabo cannot delete an instance, it removes it at the end of
    /// the paid term.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c> with the contract end date when the cancellation was sent now, <c>AlreadyApplied</c> with the end
    /// date the instance already has, or with <see cref="VirtualServerTermination.Removed"/> when the instance is gone, or
    /// <c>Refused</c>.
    /// </returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<ValueResult<VirtualServerTermination, PanelRefusalReason>> TerminateOrScheduleAsync(
        IContaboApi api,
        PanelService service,
        CancellationToken ct)
    {
        var gone = ValueResult<VirtualServerTermination, PanelRefusalReason>.AlreadyDone(VirtualServerTermination.Removed);
        if (ContaboReferences.Parse(service.ProvisioningRef) is not { } id)
        {
            return gone;
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure == ContaboFailure.NotFound)
        {
            return await RemoveSecretsAsync(api, service.ServiceId, gone, ct);
        }

        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Value<VirtualServerTermination>(failure);
        }

        var instance = read.Value;
        if (ContaboInstanceStatuses.IsPoweredOn(instance.Status))
        {
            var stopped = await api.PowerAsync(id, ContaboPowerAction.Stop, ct);
            if (stopped.Failure == ContaboFailure.NotFound)
            {
                return await RemoveSecretsAsync(api, service.ServiceId, gone, ct);
            }

            if (stopped.Failure is { } stopFailure)
            {
                return ContaboOutcomes.Value<VirtualServerTermination>(stopFailure);
            }
        }

        if (instance.CancelDate is { } scheduled)
        {
            return await RemoveSecretsAsync(
                api,
                service.ServiceId,
                ValueResult<VirtualServerTermination, PanelRefusalReason>.AlreadyDone(RemovalOn(scheduled)),
                ct);
        }

        var cancelled = await api.CancelAsync(id, ct);
        if (cancelled.Failure == ContaboFailure.NotFound)
        {
            return await RemoveSecretsAsync(api, service.ServiceId, gone, ct);
        }

        if (cancelled.Failure is { } refused)
        {
            return ContaboOutcomes.Value<VirtualServerTermination>(refused);
        }

        _logger.LogInformation("Contabo cancelled the contract of instance {InstanceId}.", id);
        return await RemoveSecretsAsync(
            api,
            service.ServiceId,
            ValueResult<VirtualServerTermination, PanelRefusalReason>.Done(RemovalOn(cancelled.Value.CancelDate)),
            ct);
    }

    /// <summary>
    /// Stops an instance and cancels its contract, and answers without the removal date.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c> or <c>Refused</c>, as <see cref="TerminateOrScheduleAsync"/> answers.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<PanelActionResult> TerminateAsync(IContaboApi api, PanelService service, CancellationToken ct)
    {
        var result = await TerminateOrScheduleAsync(api, service, ct);
        return result.Outcome switch
        {
            PanelOperationOutcome.Succeeded => PanelActionResult.Done(),
            PanelOperationOutcome.AlreadyApplied => PanelActionResult.AlreadyDone(),
            _ => PanelActionResult.Refused(result.Reason ?? PanelRefusalReason.Other),
        };
    }

    /// <summary>
    /// Reinstalls an instance from an image with the root password the host sent.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="context">The rebuild the host sent.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with no generated password (the requested one is applied), <c>NotFound</c> or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown, or the instance is still being set up.</exception>
    public async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> RebuildAsync(
        IContaboApi api,
        VirtualServerRebuildContext context,
        CancellationToken ct)
    {
        if (ContaboReferences.Parse(context.Service.ProvisioningRef) is not { } id)
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Value<VirtualServerRootPassword>(failure);
        }

        if (await _marks.IsSetAsync(id, ContaboMark.Suspended, ct))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
        }

        if (!ContaboImageIds.IsWellFormed(context.ImageId))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.ImageUnknown);
        }

        RequireNotBeingSetUp(read.Value);
        var image = await api.GetImageAsync(context.ImageId, ct);
        if (image.Failure is { } imageFailure)
        {
            return imageFailure == ContaboFailure.NotFound
                ? ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.ImageUnknown)
                : ContaboOutcomes.Value<VirtualServerRootPassword>(imageFailure);
        }

        var installation = await InstallationAsync(
            api,
            context.Service.ServiceId,
            image.Value,
            context.RootPassword,
            context.SshPublicKey,
            ct);
        if (installation.Failure is not null)
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(installation.Refusal);
        }

        var reinstalled = await api.ReinstallAsync(id, installation.Value, ct);
        if (reinstalled.Failure is { } refused)
        {
            return ContaboOutcomes.Value<VirtualServerRootPassword>(refused);
        }

        _logger.LogInformation("Contabo is reinstalling instance {InstanceId}.", id);
        return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Done(new VirtualServerRootPassword(null));
    }

    /// <summary>
    /// Answers a plan change. The API documents a call that lists upgrade offers but no call that submits one, so a move
    /// to another plan is not supported; a server already on the plan is.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="context">The plan change the host sent.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for the current plan, <c>NotSupported</c> for another one, <c>NotFound</c> or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<PanelActionResult> ChangePlanAsync(
        IContaboApi api,
        PanelChangePackageContext context,
        CancellationToken ct)
    {
        if (ContaboReferences.Parse(context.Service.ProvisioningRef) is not { } id)
        {
            return PanelActionResult.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Action(failure);
        }

        return string.Equals(read.Value.ProductId, context.Package.Name, StringComparison.Ordinal)
            ? PanelActionResult.AlreadyDone()
            : PanelActionResult.NotSupported();
    }

    /// <summary>
    /// Sets the root password of an instance to the one the host sent.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="context">The reset the host sent.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with no generated password, <c>NotFound</c> or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown, or the instance is still being set up.</exception>
    public async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> ResetRootPasswordAsync(
        IContaboApi api,
        PanelChangePasswordContext context,
        CancellationToken ct)
    {
        if (ContaboReferences.Parse(context.Service.ProvisioningRef) is not { } id)
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Value<VirtualServerRootPassword>(failure);
        }

        if (await _marks.IsSetAsync(id, ContaboMark.Suspended, ct))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
        }

        RequireNotBeingSetUp(read.Value);
        var secret = await _secrets.SaveAsync(
            api,
            ContaboSecretNames.RootPassword(context.Service.ServiceId),
            ContaboSecretKind.Password,
            context.NewPassword,
            ct);
        if (secret.Failure is { } secretFailure)
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PasswordRefusal(secretFailure));
        }

        var reset = await api.ResetPasswordAsync(id, secret.Value.Value, ct);
        if (reset.Failure is { } refused)
        {
            return ContaboOutcomes.Value<VirtualServerRootPassword>(refused);
        }

        _logger.LogInformation("Contabo is resetting the root password of instance {InstanceId}.", id);
        return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Done(new VirtualServerRootPassword(null));
    }

    /// <summary>
    /// Checks a create before anything is sent.
    /// </summary>
    /// <param name="context">The create.</param>
    /// <param name="region">The region setting.</param>
    /// <param name="period">The period setting.</param>
    /// <returns>The refusal, or <see langword="null"/> when the create can be sent.</returns>
    private static PanelRefusalReason? Check(VirtualServerCreateContext context, string? region, string? period)
    {
        if (!ContaboNames.IsValid(context.Name))
        {
            return PanelRefusalReason.NameInvalid;
        }

        if (!ContaboPlans.IsKnown(context.Plan.Name))
        {
            return PanelRefusalReason.PackageUnknown;
        }

        if (!ContaboImageIds.IsWellFormed(context.ImageId))
        {
            return PanelRefusalReason.ImageUnknown;
        }

        var regionToUse = context.LocationId ?? region ?? ContaboRegions.Default;
        if (!ContaboRegions.IsKnown(regionToUse) || ContaboPeriods.Parse(period) is null)
        {
            return PanelRefusalReason.Other;
        }

        return null;
    }

    /// <summary>
    /// Translates a refusal of the secrets store for a root password: a value the policy refuses is a rejected password.
    /// </summary>
    /// <param name="failure">The refusal.</param>
    /// <returns>The reason for the host.</returns>
    private static PanelRefusalReason PasswordRefusal(ContaboFailure failure)
    {
        return failure == ContaboFailure.Rejected ? PanelRefusalReason.PasswordRejected : ContaboErrors.ToRefusal(failure);
    }

    /// <summary>
    /// Throws for an instance that is still being set up, because a reinstall or a reset sent then would race the
    /// installation the platform is running.
    /// </summary>
    /// <param name="instance">The instance as read.</param>
    /// <exception cref="ContaboApiException">The instance is still being set up.</exception>
    private static void RequireNotBeingSetUp(ContaboInstance instance)
    {
        if (ContaboInstanceStatuses.IsBeingSetUp(instance.Status))
        {
            throw new ContaboApiException(ContaboApiFailureKind.Unsettled, "the instance is still being set up");
        }
    }

    /// <summary>
    /// Describes an instance for the host.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The reference and the addresses; the password the host sent is the one applied, so none is generated.</returns>
    private static VirtualServerInstance ToVirtualServer(ContaboInstance instance)
    {
        return new VirtualServerInstance(ContaboReferences.Format(instance.Id), instance.Ipv4, instance.Ipv6, null);
    }

    /// <summary>
    /// Tells whether the platform lists a location id among the regions a server can be created in.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="locationId">The location the host chose.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when it is listed, <see langword="false"/> when not, <see langword="null"/> when the listing was refused.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    private static async Task<bool?> IsListedAsync(IContaboApi api, string locationId, CancellationToken ct)
    {
        var centres = await api.ListDataCentersAsync(ct);
        if (centres.Failure is not null)
        {
            return null;
        }

        return ContaboReadOperations.Locations(centres.Value).Any(
            location => string.Equals(location.Id, locationId, StringComparison.Ordinal));
    }

    /// <summary>
    /// Stores the root password and the SSH key of a service and describes the installation that uses them.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="serviceId">The host's service id, which names the secrets.</param>
    /// <param name="image">The image to install.</param>
    /// <param name="rootPassword">The root password; never logged.</param>
    /// <param name="sshPublicKey">A public SSH key, or <see langword="null"/> or empty for none.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The installation, or the refusal for the host.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    private async Task<ContaboPrepared> InstallationAsync(
        IContaboApi api,
        int serviceId,
        ContaboImage image,
        string rootPassword,
        string? sshPublicKey,
        CancellationToken ct)
    {
        var password = await _secrets.SaveAsync(
            api,
            ContaboSecretNames.RootPassword(serviceId),
            ContaboSecretKind.Password,
            rootPassword,
            ct);
        if (password.Failure is { } passwordFailure)
        {
            return ContaboPrepared.Refuse(PasswordRefusal(passwordFailure));
        }

        long? keyId = null;
        if (!string.IsNullOrWhiteSpace(sshPublicKey))
        {
            var key = await _secrets.SaveAsync(api, ContaboSecretNames.SshKey(serviceId), ContaboSecretKind.Ssh, sshPublicKey, ct);
            if (key.Failure is { } keyFailure)
            {
                return ContaboPrepared.Refuse(ContaboErrors.ToRefusal(keyFailure));
            }

            keyId = key.Value.Value;
        }

        return ContaboPrepared.Ready(
            new ContaboInstallation(image.Id, password.Value.Value, keyId, ContaboDefaultUsers.For(image.OsType)));
    }

    /// <summary>
    /// Removes the secrets of a service and answers what the terminate decided. A refusal of the secrets store is logged
    /// and does not change the answer: the contract is what the host asked to end.
    /// </summary>
    /// <typeparam name="T">The kind of answer.</typeparam>
    /// <param name="api">The account.</param>
    /// <param name="serviceId">The host's service id.</param>
    /// <param name="answer">The answer of the terminate.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><paramref name="answer"/>.</returns>
    /// <exception cref="ContaboApiException">The outcome of a secrets call is unknown, so the host repeats the terminate.</exception>
    private async Task<T> RemoveSecretsAsync<T>(
        IContaboApi api,
        int serviceId,
        T answer,
        CancellationToken ct)
    {
        var removed = await _secrets.DeleteAllAsync(api, serviceId, ct);
        if (removed.Failure is { } failure)
        {
            _logger.LogWarning(
                "Contabo refused to remove the stored secrets of service {ServiceId} ({Failure}).",
                serviceId,
                failure);
        }

        return answer;
    }

    /// <summary>
    /// Builds the termination for the day the contract ends. Contabo documents <c>cancelDate</c> of the cancel answer as
    /// a date-only value (<c>format: date</c>, "The date on which the instance will be cancelled"), with no time and no
    /// zone. The day is read as a calendar day, so the removal is placed at the start of that day in UTC (offset zero),
    /// the earliest moment the platform may remove the instance. It never depends on the time zone of the host.
    /// </summary>
    /// <param name="date">The day the contract ends.</param>
    /// <returns>The termination.</returns>
    private static VirtualServerTermination RemovalOn(DateOnly date)
    {
        return new VirtualServerTermination(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
    }
}
