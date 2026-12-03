using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Store;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Application;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

/// <summary>
/// The provider wired the way the host wires it, with the real classes and only the outside faked: a fake Contabo behind
/// a fake transport, a recording logger, an in-memory plugin store and a clock whose pauses take no time. It is the one
/// place a provider is built in the tests, and it also builds the contexts the tests send. The host name is the real one
/// of the API, as the plugin sends nothing anywhere else; the fake platform answers in its place.
/// </summary>
internal sealed class ProviderHarness
{
    /// <summary>
    /// The root password every sample create asks for; synthetic, and good for the documented policy.
    /// </summary>
    public const string SamplePassword = "Sample-pass-9154!";

    /// <summary>
    /// The public key every sample create with a key sends; synthetic.
    /// </summary>
    public const string SampleKey = "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAISAMPLEKEY sample@example.test";

    /// <summary>
    /// The host name of the saved server: the API's own, which the fake platform answers.
    /// </summary>
    public const string Host = "api.contabo.com";

    /// <summary>
    /// The service id of every sample context.
    /// </summary>
    public const int ServiceId = 42;

    /// <summary>
    /// The moment the clock starts at.
    /// </summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 2, 9, 30, 0, TimeSpan.Zero);

    /// <summary>
    /// Initializes the harness with an empty account and the settings EU and one month.
    /// </summary>
    /// <param name="region">The value of the region setting, or <see langword="null"/> to leave it out.</param>
    /// <param name="period">The value of the period setting, or <see langword="null"/> to leave it out.</param>
    public ProviderHarness(string? region = "EU", string? period = "1")
    {
        Cloud = new FakeContabo();
        Transport = new FakePanelTransport(Cloud);
        Log = new RecordingLogger<ContaboProvisioningProvider>();
        Clock = new SteppingClock(Now);
        Store = new InMemoryPluginStore();
        var settings = new Dictionary<string, string?>();
        if (region is not null)
        {
            settings["integration:contabo:region"] = region;
        }

        if (period is not null)
        {
            settings["integration:contabo:period"] = period;
        }

        Provider = new ContaboProvisioningProvider(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            Log,
            Transport,
            Store,
            Clock);
    }

    /// <summary>Gets the fake Contabo.</summary>
    public FakeContabo Cloud { get; }

    /// <summary>Gets the fake transport.</summary>
    public FakePanelTransport Transport { get; }

    /// <summary>Gets the logger the provider writes to.</summary>
    public RecordingLogger<ContaboProvisioningProvider> Log { get; }

    /// <summary>Gets the plugin store the provider keeps its marks in.</summary>
    public InMemoryPluginStore Store { get; }

    /// <summary>Gets the clock.</summary>
    public SteppingClock Clock { get; }

    /// <summary>Gets the provider under test.</summary>
    public ContaboProvisioningProvider Provider { get; }

    /// <summary>
    /// Builds the saved server of the fake, reached over HTTPS on the default port, with the four credentials.
    /// </summary>
    /// <param name="password">The API password to use.</param>
    /// <param name="useSsl">The server's SSL setting.</param>
    /// <param name="host">The host name.</param>
    /// <returns>The server.</returns>
    public static PanelServerConnection Server(
        string? password = FakeContabo.ApiPassword,
        bool useSsl = true,
        string host = Host)
    {
        return new PanelServerConnection(
            7,
            "contabo-one",
            host,
            null,
            null,
            useSsl,
            FakeContabo.ApiUser,
            null,
            FakeContabo.ClientSecret,
            FakeContabo.ClientId,
            password);
    }

    /// <summary>
    /// Builds the service of a reference.
    /// </summary>
    /// <param name="reference">The instance's reference, or <see langword="null"/> for a create.</param>
    /// <returns>The service.</returns>
    public static PanelService Service(string? reference)
    {
        return new PanelService(ServiceId, reference);
    }

    /// <summary>
    /// Builds the context of an operation on one instance.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The context.</returns>
    public static PanelAccountContext On(FakeInstance instance)
    {
        return new PanelAccountContext(Server(), Service(ContaboReferences.Format(instance.Id)));
    }

    /// <summary>
    /// Builds the context of an operation on an instance the platform does not hold.
    /// </summary>
    /// <returns>The context.</returns>
    public static PanelAccountContext OnUnknown()
    {
        return new PanelAccountContext(Server(), Service("999999"));
    }

    /// <summary>
    /// Builds a catalogue context.
    /// </summary>
    /// <returns>The context.</returns>
    public static VirtualServerCatalogContext Catalog()
    {
        return new VirtualServerCatalogContext(Server());
    }

    /// <summary>
    /// Builds a create for the sample client.
    /// </summary>
    /// <param name="name">The name the host chose.</param>
    /// <param name="plan">The product id.</param>
    /// <param name="image">The image id.</param>
    /// <param name="sshKey">An SSH public key, or <see langword="null"/> for none.</param>
    /// <param name="password">The root password.</param>
    /// <param name="location">The location the host chose, or <see langword="null"/>.</param>
    /// <returns>The context.</returns>
    public static VirtualServerCreateContext Create(
        string name = "web-0142",
        string plan = "V153",
        string image = FakeContabo.UbuntuImage,
        string? sshKey = null,
        string password = SamplePassword,
        string? location = null)
    {
        return new VirtualServerCreateContext(
            Server(),
            Service(null),
            new PanelClientRef("client-1", "owner@example.test", "Sample Client"),
            new PanelPackage(plan),
            image,
            name,
            password,
            sshKey)
        {
            LocationId = location,
        };
    }

    /// <summary>
    /// Tells whether the provider has marked an instance suspended, by reading the store the way the provider does.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns><see langword="true"/> when the mark is set.</returns>
    public async Task<bool> IsSuspendedAsync(FakeInstance instance)
    {
        return await Store.GetAsync(ContaboMarkKeys.For(instance.Id, ContaboMark.Suspended), CancellationToken.None) is not null;
    }

    /// <summary>
    /// Marks an instance suspended, as if the provider had done it earlier.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns>A task that completes when the mark is in the store.</returns>
    public Task SuspendAsync(FakeInstance instance)
    {
        return Store.SetAsync(
            ContaboMarkKeys.For(instance.Id, ContaboMark.Suspended),
            ContaboMarkKeys.SetValue,
            CancellationToken.None);
    }

    /// <summary>
    /// Gets every logged line and the printed form of the given results, for the secret checks.
    /// </summary>
    /// <param name="results">Results to include.</param>
    /// <returns>The text.</returns>
    public string Everything(params object?[] results)
    {
        return string.Join('\n', Log.Lines.Concat(results.Select(r => r?.ToString() ?? string.Empty)));
    }
}
