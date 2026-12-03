using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.Store;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// Contabo as a Hostpanel virtual server plugin (<see cref="IVirtualServerPlugin"/>, with the server listing of
/// <see cref="IVirtualServerListPlugin"/> and the region catalogue of <see cref="IVirtualServerLocationPlugin"/>). One
/// instance serves every Contabo account: each call carries its server record, which holds the four OAuth2 credentials,
/// and the plugin keeps no state between calls other than the access tokens it caches in memory until they expire. The
/// provisioning reference of a virtual server is its Contabo instance id.
/// </summary>
/// <remarks>
/// A create is a paid order keyed on the display name the host chose, so a repeated create finds the instance and answers
/// <see cref="PanelOperationOutcome.AlreadyApplied"/> instead of ordering a second one. Contabo applies the root password
/// the host sends, so no password is generated and none can be lost. A terminate stops the instance and cancels the
/// contract (<see cref="IVirtualServerScheduledTerminatePlugin"/>): Contabo has no immediate deletion in its API, and the
/// instance is billed and removed at the end of its contract period. A plan
/// change to another product and a console session have no call in the API and answer
/// <see cref="PanelOperationOutcome.NotSupported"/>. An answer that is not a clear, final refusal (a rate limit, a server
/// error, a platform that cannot be reached, any other client error) is thrown, so the host retries and never reports a
/// server it could not confirm as active. The platform's own sentences are never read, returned or logged.
/// </remarks>
public sealed class ContaboProvisioningProvider
    : ProvisioningProviderBase, IVirtualServerListPlugin, IVirtualServerLocationPlugin, IVirtualServerScheduledTerminatePlugin
{
    /// <summary>
    /// The plugin id as declared in plugin.json.
    /// </summary>
    public const string PluginId = "contabo";

    /// <summary>
    /// The host's transport, the only way the plugin reaches the platform.
    /// </summary>
    private readonly IPanelTransport _transport;

    /// <summary>
    /// The clock the deadlines, the waits, the token lifetimes and the usage figures are measured on.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// The access tokens of the accounts, kept in memory until shortly before they expire.
    /// </summary>
    private readonly ContaboTokenCache _tokens = new();

    /// <summary>
    /// Start, stop, restart, suspend and unsuspend.
    /// </summary>
    private readonly ContaboPowerOperations _power;

    /// <summary>
    /// Create, terminate, rebuild, change plan and password reset.
    /// </summary>
    private readonly ContaboLifecycleOperations _lifecycle;

    /// <summary>
    /// Usage, catalogues and listing.
    /// </summary>
    private readonly ContaboReadOperations _reads;

    /// <summary>
    /// Initializes the provider; called by the plugin activator through its one public constructor.
    /// </summary>
    /// <param name="configuration">The configuration the host composed for this plugin; it holds no server data.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every request is sent on.</param>
    /// <param name="store">The host's plugin-wide store, where the marks of the instances are kept.</param>
    public ContaboProvisioningProvider(
        IConfiguration configuration,
        ILogger<ContaboProvisioningProvider> logger,
        IPanelTransport transport,
        IPluginStore store)
        : this(configuration, logger, transport, store, TimeProvider.System)
    {
    }

    /// <summary>
    /// Test seam: initializes the provider with a clock the test controls. Internal, so the activator never sees it.
    /// </summary>
    /// <param name="configuration">The configuration the host composed for this plugin.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport.</param>
    /// <param name="store">The host's plugin-wide store.</param>
    /// <param name="time">The clock the deadlines, the waits, the token lifetimes and the usage figures are measured on.</param>
    internal ContaboProvisioningProvider(
        IConfiguration configuration,
        ILogger<ContaboProvisioningProvider> logger,
        IPanelTransport transport,
        IPluginStore store,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        _transport = transport;
        _time = time;
        var marks = new ContaboMarkStore(store);
        _power = new ContaboPowerOperations(logger, marks, new ContaboStateWait(time));
        _lifecycle = new ContaboLifecycleOperations(logger, marks, new ContaboSecretStore(logger));
        _reads = new ContaboReadOperations(time, marks);
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> CreateServerAsync(
        VirtualServerCreateContext context,
        CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            Denied<VirtualServerInstance>(),
            api => _lifecycle.CreateAsync(api, context, Setting(ContaboConfigKeys.Region), Setting(ContaboConfigKeys.Period), ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> StartServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _power.StartAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> StopServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _power.StopAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> RebootServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _power.RebootAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> SuspendServerAsync(PanelSuspendContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _power.SuspendAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> UnsuspendServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _power.UnsuspendAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> TerminateServerAsync(PanelTerminateContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _lifecycle.TerminateAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerTermination, PanelRefusalReason>> TerminateOrScheduleServerAsync(
        PanelTerminateContext context,
        CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            Denied<VirtualServerTermination>(),
            api => _lifecycle.TerminateOrScheduleAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> RebuildServerAsync(
        VirtualServerRebuildContext context,
        CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            Denied<VirtualServerRootPassword>(),
            api => _lifecycle.RebuildAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> ChangePlanAsync(PanelChangePackageContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _lifecycle.ChangePlanAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> ResetRootPasswordAsync(
        PanelChangePasswordContext context,
        CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            Denied<VirtualServerRootPassword>(),
            api => _lifecycle.ResetRootPasswordAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerConsole, PanelRefusalReason>> CreateConsoleSessionAsync(
        PanelAccountContext context,
        CancellationToken ct)
    {
        return Task.FromResult(ContaboReadOperations.Console());
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerUsage, PanelRefusalReason>> GetServerUsageAsync(
        PanelAccountContext context,
        CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<VirtualServerUsage>(), api => _reads.UsageAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>> ListImagesAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            Denied<IReadOnlyList<VirtualServerImage>>(),
            api => _reads.ListImagesAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>> ListPlansAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return Task.FromResult(ContaboReadOperations.Plans());
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>> ListLocationsAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            Denied<IReadOnlyList<VirtualServerLocation>>(),
            api => _reads.ListLocationsAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestServerConnectionAsync(PanelTestConnectionContext context, CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured),
            api => ContaboReadOperations.TestConnectionAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<PanelAccountListResult> ListServersAsync(PanelListAccountsContext context, CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            PanelAccountListResult.Refused(PanelRefusalReason.AccessDenied),
            api => _reads.ListServersAsync(api, context.Cursor, ct));
    }

    /// <summary>
    /// Builds the answer of an operation that returns no value when the saved server cannot be called.
    /// </summary>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static PanelActionResult DeniedAction()
    {
        return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Builds the answer of an operation that returns a value when the saved server cannot be called.
    /// </summary>
    /// <typeparam name="T">The kind of value the operation answers.</typeparam>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static ValueResult<T, PanelRefusalReason> Denied<T>()
        where T : class
    {
        return ValueResult<T, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Reads a setting.
    /// </summary>
    /// <param name="key">The setting key, one of <see cref="ContaboConfigKeys"/>.</param>
    /// <returns>The value without surrounding spaces, or <see langword="null"/> when the setting is empty.</returns>
    private string? Setting(string key)
    {
        var value = GetConfig(key)?.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>
    /// Runs an operation against the account a saved server points to.
    /// </summary>
    /// <typeparam name="TResult">The kind of answer the operation gives.</typeparam>
    /// <param name="server">The server record the host saved.</param>
    /// <param name="unusable">
    /// The answer when the record cannot be called: a credential missing, no SSL, or a host name or port other than the
    /// API's. Nothing is sent then.
    /// </param>
    /// <param name="run">The operation.</param>
    /// <returns>The answer of the operation, or <paramref name="unusable"/>.</returns>
    private Task<TResult> OnAccountAsync<TResult>(
        PanelServerConnection server,
        TResult unusable,
        Func<IContaboApi, Task<TResult>> run)
    {
        var endpoint = ContaboEndpoint.TryCreate(server);
        return endpoint is null
            ? Task.FromResult(unusable)
            : run(new ContaboApiClient(_transport.CreateClient(), endpoint, _time, Logger, ContaboLimits.Default, _tokens));
    }
}
