using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Infrastructure;

/// <summary>
/// What goes over the wire: authentication, the token cache, the request id, the addresses and what a failure reveals.
/// </summary>
public sealed class ContaboSenderTests
{
    /// <summary>
    /// The token is requested with the documented password grant, once, and reused by later calls until it expires.
    /// </summary>
    [Fact]
    public async Task Token_IsRequestedOnceAndCachedUntilItExpires()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();

        await harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None);
        await harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None);
        Assert.Equal(1, harness.Cloud.TokensIssued);

        harness.Clock.Advance(TimeSpan.FromSeconds(harness.Cloud.TokenLifetimeSeconds));
        await harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None);

        Assert.Equal(2, harness.Cloud.TokensIssued);
        var token = harness.Cloud.Requests.First(r => r.Host == "auth.contabo.com");
        Assert.Equal(HttpMethod.Post, token.Method);
        Assert.Contains("grant_type=password", token.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// A cached token the platform has revoked is dropped and the call is repeated once with a fresh token.
    /// </summary>
    [Fact]
    public async Task Token_RevokedOnThePlatform_IsRenewedOnce()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        await harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None);
        harness.Cloud.RevokeTokens();

        var result = await harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(2, harness.Cloud.TokensIssued);
    }

    /// <summary>
    /// Wrong credentials are a refusal with AccessDenied, never an exception, and the OAuth2 error text is not logged.
    /// </summary>
    [Fact]
    public async Task Token_WrongCredentials_IsAccessDenied()
    {
        var harness = new ProviderHarness();
        var context = new PanelAccountContext(
            ProviderHarness.Server(password: "Wrong-pass-0000"),
            ProviderHarness.Service("100"));

        var result = await harness.Provider.StartServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.DoesNotContain("Invalid user credentials", harness.Everything(result), StringComparison.Ordinal);
    }

    /// <summary>
    /// Every API request carries a fresh version 4 UUID as its x-request-id, as the API requires; none is reused, so the
    /// header is never mistaken for an idempotency key.
    /// </summary>
    [Fact]
    public async Task ApiRequests_CarryAFreshRequestIdEach()
    {
        var harness = new ProviderHarness();

        await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);
        await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        var ids = harness.Cloud.Requests.Where(r => r.Host == "api.contabo.com").Select(r => r.RequestId).ToList();
        Assert.NotEmpty(ids);
        Assert.All(ids, id => Assert.Matches(FakeContabo.RequestIdPattern(), id ?? string.Empty));
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    /// <summary>
    /// Requests go over HTTPS on port 443 to the API and the token endpoint only, and the credentials travel only in the
    /// form of the token request, never in an address, an API request or a log line.
    /// </summary>
    [Fact]
    public async Task Credentials_TravelOnlyToTheTokenEndpoint()
    {
        var harness = new ProviderHarness();

        await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.All(harness.Cloud.Requests, r =>
        {
            Assert.Equal("https", r.Scheme);
            Assert.Equal(443, r.Port);
            Assert.Contains(r.Host, new[] { "api.contabo.com", "auth.contabo.com" });
        });
        foreach (var request in harness.Cloud.Requests.Where(r => r.Host == "api.contabo.com"))
        {
            var text = request.Path + string.Join('&', request.Query.Values) + request.Body + request.Authorization;
            Assert.DoesNotContain(FakeContabo.ClientSecret, text, StringComparison.Ordinal);
            Assert.DoesNotContain(FakeContabo.ApiPassword, text, StringComparison.Ordinal);
        }

        Assert.DoesNotContain(FakeContabo.ApiPassword, harness.Everything(), StringComparison.Ordinal);
        Assert.DoesNotContain(FakeContabo.ClientSecret, harness.Everything(), StringComparison.Ordinal);
    }

    /// <summary>
    /// A redirect is never followed into a refusal or a success: it is thrown, and the exception names no address.
    /// </summary>
    [Fact]
    public async Task Redirect_IsThrown()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.Override = request => request.Host == "api.contabo.com"
            ? new HttpResponseMessage(HttpStatusCode.Found) { Headers = { Location = new Uri("https://example.test/") } }
            : null;

        var exception = await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None));

        Assert.Equal(ContaboApiFailureKind.Unexpected, exception.Kind);
        Assert.DoesNotContain("example.test", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A server error is thrown with its kind, and the vendor's message is neither in the exception nor in a log line.
    /// </summary>
    [Fact]
    public async Task ServerError_IsThrownWithoutTheVendorText()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();
        harness.Cloud.Override = request => request.Host == "api.contabo.com"
            ? FakeContabo.Error(HttpStatusCode.InternalServerError, "database 10.0.0.7 unavailable")
            : null;

        var exception = await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None));

        Assert.Equal(ContaboApiFailureKind.ServerError, exception.Kind);
        Assert.DoesNotContain("10.0.0.7", exception.Message + harness.Everything(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The plugin reaches the platform only through the host's transport, one client per operation.
    /// </summary>
    [Fact]
    public async Task Calls_UseTheHostTransport()
    {
        var harness = new ProviderHarness();
        var instance = harness.Cloud.Add();

        await harness.Provider.GetServerUsageAsync(ProviderHarness.On(instance), CancellationToken.None);

        Assert.Equal(1, harness.Transport.ClientsCreated);
    }
}
