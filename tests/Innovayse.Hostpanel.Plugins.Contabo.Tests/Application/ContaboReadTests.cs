using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Application;

/// <summary>
/// Usage, console, catalogues, listing and connection test.
/// </summary>
public sealed class ContaboReadTests
{
    /// <summary>
    /// The usage answers the power state and the memory and disk of the instance in bytes, and nothing it does not have.
    /// </summary>
    [Fact]
    public async Task GetServerUsage_Running_AnswersStateAndSizes()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();

        var result = await harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var usage = Assert.IsType<VirtualServerUsage>(result.Value);
        Assert.Equal(VirtualServerPowerState.Running, usage.State);
        Assert.Equal(8192L * 1024 * 1024, usage.MemoryLimitBytes);
        Assert.Equal(102400L * 1024 * 1024, usage.DiskLimitBytes);
        Assert.Null(usage.CpuPercent);
        Assert.Null(usage.BandwidthUsedBytes);
        Assert.Equal(ProviderHarness.Now, usage.ReadAt);
    }

    /// <summary>
    /// A suspended, stopped instance reports the suspended state.
    /// </summary>
    [Fact]
    public async Task GetServerUsage_Suspended_AnswersSuspended()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add(status: "stopped");
        await harness.SuspendAsync(instance);

        var result = await harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None);

        Assert.Equal(VirtualServerPowerState.Suspended, result.Value?.State);
    }

    /// <summary>
    /// The reads of a known server answer values, and the console is NotSupported, as the SDK contract allows.
    /// </summary>
    [Fact]
    public async Task Reads_KnownServer_AnswerValuesOrNotSupported()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();

        await VirtualServerContract.AssertReadsAnswerValuesAsync(harness.Provider, ProviderHarness.On(instance));
        var console = await harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(instance), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, console.Outcome);
    }

    /// <summary>
    /// The plans and the images are well formed, each once, as the SDK contract requires.
    /// </summary>
    [Fact]
    public async Task Catalog_IsWellFormed()
    {
        var harness = new ProviderHarness();

        await VirtualServerContract.AssertCatalogIsWellFormedAsync(harness.Provider, ProviderHarness.Catalog());
        var images = await harness.Provider.ListImagesAsync(ProviderHarness.Catalog(), CancellationToken.None);
        var plans = await harness.Provider.ListPlansAsync(ProviderHarness.Catalog(), CancellationToken.None);

        Assert.Equal(new[] { FakeContabo.UbuntuImage, FakeContabo.WindowsImage }, images.Value?.Select(i => i.Id).ToArray());
        Assert.Contains(plans.Value ?? [], plan => plan.Name == "V153" && plan.DiskBytes == 100L * 1024 * 1024 * 1024);
        Assert.DoesNotContain(plans.Value ?? [], plan => plan.Name == "V93");
    }

    /// <summary>
    /// The locations are the regions that host servers and that a create accepts, each once: two EU data centres make one
    /// location, an object storage only region and an unknown region are left out.
    /// </summary>
    [Fact]
    public async Task ListLocations_DataCentres_AnswersEachServerRegionOnce()
    {
        var harness = new ProviderHarness();

        await VirtualServerContract.AssertLocationsAreWellFormedAsync(harness.Provider, ProviderHarness.Catalog());
        var result = await harness.Provider.ListLocationsAsync(ProviderHarness.Catalog(), CancellationToken.None);

        var locations = Assert.IsAssignableFrom<IReadOnlyList<VirtualServerLocation>>(result.Value);
        Assert.Equal(new[] { "EU", "SIN" }, locations.Select(l => l.Id).ToArray());
        Assert.Equal("European Union", locations[0].Name);
        Assert.All(locations, l => Assert.Null(l.AvailablePlans));
    }

    /// <summary>
    /// The listing follows the page cursor to the end and answers every instance once, a suspended one as suspended.
    /// </summary>
    [Fact]
    public async Task ListServers_SeveralPages_IsComplete()
    {
        var harness = new ProviderHarness();
        harness.Cloud.PageLimit = 2;
        var instances = Enumerable.Range(1, 5).Select(n => harness.Cloud.Add("web-" + n)).ToList();
        await harness.SuspendAsync(instances[2]);

        var all = await VirtualServerContract.AssertListServersIsCompleteAsync(harness.Provider, ProviderHarness.Server(), 10);

        Assert.Equal(5, all.Count);
        Assert.Equal(PanelAccountStatus.Suspended, all.Single(a => a.Domain == "web-3").Status);
        Assert.Equal("V153", all[0].PackageName);
    }

    /// <summary>
    /// The connection test answers the number of instances for good credentials, AuthenticationFailed for a wrong
    /// password, and NotConfigured for a record without credentials.
    /// </summary>
    [Fact]
    public async Task TestConnection_Credentials_AnswersTheOutcome()
    {
        var harness = new ProviderHarness();
        harness.Cloud.Add();

        var good = await VirtualServerContract.AssertTestConnectionAnswersAsync(
            harness.Provider,
            new PanelTestConnectionContext(ProviderHarness.Server()));
        var wrong = await harness.Provider.TestServerConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server(password: "Wrong-pass-0000")),
            CancellationToken.None);
        var missing = await harness.Provider.TestServerConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server(password: null)),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, good.Outcome);
        Assert.Equal(1, good.AccountCount);
        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, wrong.Outcome);
        Assert.Equal(PanelConnectionOutcome.NotConfigured, missing.Outcome);
    }
}
