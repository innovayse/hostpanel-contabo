using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Infrastructure;

/// <summary>
/// The endpoint of a saved server: the credentials go to Contabo's own hosts over HTTPS only.
/// </summary>
public sealed class ContaboEndpointTests
{
    /// <summary>
    /// A complete record for the API host gets an endpoint whose printed form shows no credential.
    /// </summary>
    [Fact]
    public void TryCreate_CompleteRecord_HidesTheCredentials()
    {
        var endpoint = ContaboEndpoint.TryCreate(ProviderHarness.Server());

        Assert.NotNull(endpoint);
        Assert.Equal(new Uri("https://api.contabo.com/"), endpoint.BaseAddress);
        Assert.Equal(
            new Uri("https://auth.contabo.com/auth/realms/contabo/protocol/openid-connect/token"),
            endpoint.TokenAddress);
        Assert.DoesNotContain(FakeContabo.ClientSecret, endpoint.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(FakeContabo.ApiPassword, endpoint.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(FakeContabo.ClientSecret, endpoint.CacheKey, StringComparison.Ordinal);
    }

    /// <summary>
    /// A record that names another host or port, is saved without SSL, or lacks a credential gets no endpoint.
    /// </summary>
    [Fact]
    public void TryCreate_UnsafeOrIncompleteRecord_GetsNoEndpoint()
    {
        var server = ProviderHarness.Server();

        Assert.Null(ContaboEndpoint.TryCreate(server with { Hostname = "api.contabo.com.example.test" }));
        Assert.Null(ContaboEndpoint.TryCreate(server with { Port = 8443 }));
        Assert.Null(ContaboEndpoint.TryCreate(server with { UseSsl = false }));
        Assert.Null(ContaboEndpoint.TryCreate(server with { AccountId = null }));
        Assert.Null(ContaboEndpoint.TryCreate(server with { ApiToken = " " }));
        Assert.Null(ContaboEndpoint.TryCreate(server with { Username = null }));
        Assert.Null(ContaboEndpoint.TryCreate(server with { Password = "pass\nword" }));
        Assert.NotNull(ContaboEndpoint.TryCreate(server with { Port = 443, Hostname = "API.CONTABO.COM" }));
    }

    /// <summary>
    /// An operation on a record that cannot be used sends nothing and is refused with AccessDenied.
    /// </summary>
    [Fact]
    public async Task Provider_UnusableRecord_SendsNothing()
    {
        var harness = new ProviderHarness();
        var context = new PanelAccountContext(ProviderHarness.Server(useSsl: false), ProviderHarness.Service("100"));

        var result = await harness.Provider.StartServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Cloud.Requests);
    }
}
