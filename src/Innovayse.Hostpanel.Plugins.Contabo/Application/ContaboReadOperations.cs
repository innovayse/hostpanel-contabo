using System.Globalization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// Usage, console, catalogues, listing and connection test. All of them only read.
/// </summary>
internal sealed class ContaboReadOperations
{
    /// <summary>
    /// How many instances one page of the listing holds.
    /// </summary>
    private const int PageSize = 100;

    /// <summary>
    /// The clock the usage figures are stamped with.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// The marks of the instances, in the host's plugin store.
    /// </summary>
    private readonly IContaboMarks _marks;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="time">The clock the usage figures are stamped with.</param>
    /// <param name="marks">The marks of the instances.</param>
    public ContaboReadOperations(TimeProvider time, IContaboMarks marks)
    {
        _time = time;
        _marks = marks;
    }

    /// <summary>
    /// Builds the locations a server can be created in from the data centres: one per region that has a data centre
    /// hosting VPS or VDS and that a create accepts. Contabo names neither a country code nor a city in a form the plugin
    /// can map without guessing, and does not say which products a region offers, so those are left empty.
    /// </summary>
    /// <param name="centres">The data centres.</param>
    /// <returns>The locations, each once, in the order the API documents the regions.</returns>
    public static IReadOnlyList<VirtualServerLocation> Locations(IReadOnlyList<ContaboDataCenter> centres)
    {
        return ContaboRegions.All
            .Select(slug => centres.FirstOrDefault(
                centre => centre.HostsServers && string.Equals(centre.RegionSlug, slug, StringComparison.Ordinal)))
            .OfType<ContaboDataCenter>()
            .Select(centre => new VirtualServerLocation(
                centre.RegionSlug,
                string.IsNullOrWhiteSpace(centre.RegionName) ? centre.RegionSlug : centre.RegionName,
                null,
                null,
                null))
            .ToArray();
    }

    /// <summary>
    /// Answers a console session. The Contabo API has no call that opens one (it documents a VNC shape but no endpoint
    /// that serves it), so a console is not supported.
    /// </summary>
    /// <returns><c>NotSupported</c>.</returns>
    public static ValueResult<VirtualServerConsole, PanelRefusalReason> Console()
    {
        return ValueResult<VirtualServerConsole, PanelRefusalReason>.NotSupported();
    }

    /// <summary>
    /// Answers the plans: the products of <see cref="ContaboPlans"/>, since the API has no product listing.
    /// </summary>
    /// <returns>Every plan once.</returns>
    public static ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason> Plans()
    {
        return ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>.Done(ContaboPlans.All);
    }

    /// <summary>
    /// Reads the power state and the size of an instance. Contabo reports no load, no use and no traffic figures.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The figures, <c>NotFound</c> or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<ValueResult<VirtualServerUsage, PanelRefusalReason>> UsageAsync(
        IContaboApi api,
        PanelService service,
        CancellationToken ct)
    {
        if (ContaboReferences.Parse(service.ProvisioningRef) is not { } id)
        {
            return ValueResult<VirtualServerUsage, PanelRefusalReason>.NotFound();
        }

        var read = await api.GetInstanceAsync(id, ct);
        if (read.Failure is { } failure)
        {
            return ContaboOutcomes.Value<VirtualServerUsage>(failure);
        }

        var instance = read.Value;
        var suspended = await _marks.IsSetAsync(id, ContaboMark.Suspended, ct);
        var usage = new VirtualServerUsage(
            ContaboInstanceStatuses.ToPowerState(instance.Status, suspended),
            null,
            null,
            instance.MemoryBytes,
            null,
            instance.DiskBytes,
            null,
            null,
            _time.GetUtcNow());
        return ValueResult<VirtualServerUsage, PanelRefusalReason>.Done(usage);
    }

    /// <summary>
    /// Lists the images the account can install.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every image once, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>> ListImagesAsync(
        IContaboApi api,
        CancellationToken ct)
    {
        var images = await api.ListImagesAsync(ct);
        if (images.Failure is { } failure)
        {
            return ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>.Refused(ContaboErrors.ToRefusal(failure));
        }

        IReadOnlyList<VirtualServerImage> list = images.Value
            .DistinctBy(image => image.Id, StringComparer.Ordinal)
            .Select(image => new VirtualServerImage(image.Id, string.IsNullOrWhiteSpace(image.Name) ? image.Id : image.Name))
            .ToArray();
        return ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>.Done(list);
    }

    /// <summary>
    /// Lists the regions a server can be created in.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every location once, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>> ListLocationsAsync(
        IContaboApi api,
        CancellationToken ct)
    {
        var centres = await api.ListDataCentersAsync(ct);
        if (centres.Failure is { } failure)
        {
            return ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>.Refused(ContaboErrors.ToRefusal(failure));
        }

        return ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>.Done(Locations(centres.Value));
    }

    /// <summary>
    /// Lists one page of the instances of the account. The cursor is the number of the next page.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="cursor">The cursor of the page wanted, or <see langword="null"/> for the first.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or a refusal (<see cref="PanelRefusalReason.Other"/> for a cursor this plugin did not hand out).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    public async Task<PanelAccountListResult> ListServersAsync(IContaboApi api, string? cursor, CancellationToken ct)
    {
        var page = 1;
        if (cursor is not null
            && (!int.TryParse(cursor, NumberStyles.None, CultureInfo.InvariantCulture, out page) || page < 1))
        {
            return PanelAccountListResult.Refused(PanelRefusalReason.Other);
        }

        var read = await api.ListInstancesAsync(page, PageSize, ct);
        if (read.Failure is { } failure)
        {
            return PanelAccountListResult.Refused(ContaboErrors.ToRefusal(failure));
        }

        var accounts = new List<PanelAccount>();
        foreach (var instance in read.Value.Items)
        {
            var suspended = await _marks.IsSetAsync(instance.Id, ContaboMark.Suspended, ct);
            accounts.Add(new PanelAccount(
                ContaboReferences.Format(instance.Id),
                string.IsNullOrEmpty(instance.DisplayName) ? null : instance.DisplayName,
                suspended ? PanelAccountStatus.Suspended : PanelAccountStatus.Active,
                instance.ProductId,
                null)
            {
                IpAddress = instance.Ipv4,
            });
        }

        var next = read.Value.HasNext ? (page + 1).ToString(CultureInfo.InvariantCulture) : null;
        return PanelAccountListResult.Page(accounts, next);
    }

    /// <summary>
    /// Checks that the credentials reach the account. Never throws for a platform that cannot be reached: that is the
    /// answer it exists to give.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The outcome, with the number of instances when connected; Contabo reports no version.</returns>
    public static async Task<PanelConnectionTestResult> TestConnectionAsync(IContaboApi api, CancellationToken ct)
    {
        try
        {
            var read = await api.ListInstancesAsync(1, 1, ct);
            return read.Failure is null
                ? PanelConnectionTestResult.Connected(null, read.Value.TotalElements)
                : PanelConnectionTestResult.Failed(PanelConnectionOutcome.AuthenticationFailed);
        }
        catch (ContaboApiException)
        {
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }
}
