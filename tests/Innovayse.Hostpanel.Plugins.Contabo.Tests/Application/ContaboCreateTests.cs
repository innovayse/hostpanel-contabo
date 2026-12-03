using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Application;

/// <summary>
/// The create: a paid order keyed on the name the host chose, which a retry must never repeat.
/// </summary>
public sealed class ContaboCreateTests
{
    /// <summary>
    /// A create for a new name orders one instance with the product, region, period, image and display name, and answers
    /// its reference and addresses with no generated password, because Contabo applied the host's password.
    /// </summary>
    [Fact]
    public async Task CreateServer_NewName_OrdersOnceAndAnswersTheAddresses()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var instance = Assert.Single(harness.Cloud.Instances.Values);
        Assert.Equal(1, harness.Cloud.Orders);
        Assert.Equal("web-0142", instance.DisplayName);
        Assert.Equal("V153", instance.ProductId);
        Assert.Equal("EU", instance.Region);
        Assert.Equal(1, instance.Period);
        Assert.Equal("root", instance.DefaultUser);
        Assert.NotNull(result.Value);
        Assert.Equal(ContaboReferences.Format(instance.Id), result.Value.ProvisioningRef);
        Assert.Equal("192.0.2.10", result.Value.IpAddress);
        Assert.Equal("2001:db8::10", result.Value.Ipv6Address);
        Assert.Null(result.Value.GeneratedPassword);
        Assert.False(result.Value.PasswordUnknown);
    }

    /// <summary>
    /// The root password reaches Contabo only as a stored secret: the order names its id, never the value.
    /// </summary>
    [Fact]
    public async Task CreateServer_RootPassword_TravelsAsAStoredSecretOnly()
    {
        var harness = new ProviderHarness();

        await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        var secret = Assert.Single(harness.Cloud.Secrets.Values);
        Assert.Equal(ContaboSecretNames.RootPassword(ProviderHarness.ServiceId), secret.Name);
        Assert.Equal(ProviderHarness.SamplePassword, secret.Value);
        var order = harness.Cloud.Requests.Single(r => r.Method == HttpMethod.Post && r.Path == "/v1/compute/instances");
        Assert.DoesNotContain(ProviderHarness.SamplePassword, order.Body, StringComparison.Ordinal);
        using var body = JsonDocument.Parse(order.Body);
        Assert.Equal(secret.Id, body.RootElement.GetProperty("rootPassword").GetInt64());
    }

    /// <summary>
    /// Repeating a create answers AlreadyApplied with the same reference every time and orders nothing more, as the SDK
    /// contract requires.
    /// </summary>
    [Fact]
    public async Task CreateServer_Repeated_IsIdempotent()
    {
        var harness = new ProviderHarness();

        await VirtualServerContract.AssertCreateIsIdempotentAsync(harness.Provider, ProviderHarness.Create(), 3);

        Assert.Single(harness.Cloud.Instances);
        Assert.Equal(1, harness.Cloud.Orders);
    }

    /// <summary>
    /// The answer of an order is lost after Contabo took it: the call throws, and the host's retry finds the instance by
    /// its name and answers AlreadyApplied without a second paid order.
    /// </summary>
    [Fact]
    public async Task CreateServer_AnswerLostAfterTheOrder_RetryDoesNotOrderAgain()
    {
        var harness = new ProviderHarness();
        var dropped = false;
        harness.Cloud.DropAnswer = request =>
        {
            var isOrder = request.Method == HttpMethod.Post && request.Path == "/v1/compute/instances";
            if (isOrder && !dropped)
            {
                dropped = true;
                return true;
            }

            return false;
        };

        var first = await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));
        var retry = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(ContaboApiFailureKind.Unreachable, first.Kind);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal(1, harness.Cloud.Orders);
        var instance = Assert.Single(harness.Cloud.Instances.Values);
        Assert.Equal(ContaboReferences.Format(instance.Id), retry.Value?.ProvisioningRef);
        Assert.False(retry.Value?.PasswordUnknown);
    }

    /// <summary>
    /// A display name filter that also matches longer names does not make another service's instance the earlier attempt.
    /// </summary>
    [Fact]
    public async Task CreateServer_OnlyALongerNameExists_OrdersANewInstance()
    {
        var harness = new ProviderHarness();
        harness.Cloud.Add("web-0142-old");

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(1, harness.Cloud.Orders);
    }

    /// <summary>
    /// A retry writes the root password secret again instead of storing a second copy.
    /// </summary>
    [Fact]
    public async Task CreateServer_SecretAlreadyStored_IsUpdatedNotDuplicated()
    {
        var harness = new ProviderHarness();
        var earlier = harness.Cloud.AddSecret(ContaboSecretNames.RootPassword(ProviderHarness.ServiceId));

        await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        var secret = Assert.Single(harness.Cloud.Secrets.Values);
        Assert.Equal(earlier.Id, secret.Id);
        Assert.Equal(ProviderHarness.SamplePassword, secret.Value);
        Assert.Equal(earlier.Id, Assert.Single(harness.Cloud.Instances.Values).RootPasswordSecret);
    }

    /// <summary>
    /// Contabo refuses the order with its documented 402 (it needs an additional paid service): the answer is a refusal,
    /// nothing is created, and the vendor's message is not repeated. The API documents no distinct quota or capacity code,
    /// so the reason is Other.
    /// </summary>
    [Fact]
    public async Task CreateServer_PaymentRequired_IsRefusedAndCreatesNothing()
    {
        var harness = new ProviderHarness();
        harness.Cloud.Override = request => request.Method == HttpMethod.Post && request.Path == "/v1/compute/instances"
            ? FakeContabo.Error(HttpStatusCode.PaymentRequired, "Instance limit reached for customer 54321")
            : null;

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Empty(harness.Cloud.Instances);
        Assert.DoesNotContain("54321", harness.Everything(result), StringComparison.Ordinal);
    }

    /// <summary>
    /// An order Contabo finally refuses leaves no instance, so the root password and the key stored for it are removed
    /// from the secrets store instead of staying there for good.
    /// </summary>
    [Fact]
    public async Task CreateServer_OrderRefused_RemovesTheStoredSecrets()
    {
        var harness = new ProviderHarness();
        harness.Cloud.Override = request => request.Method == HttpMethod.Post && request.Path == "/v1/compute/instances"
            ? FakeContabo.Error(HttpStatusCode.PaymentRequired)
            : null;

        var result = await harness.Provider.CreateServerAsync(
            ProviderHarness.Create(sshKey: ProviderHarness.SampleKey),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Empty(harness.Cloud.Secrets);
    }

    /// <summary>
    /// A rate limit on the order is thrown, so the host retries and the service stays pending, never active.
    /// </summary>
    [Fact]
    public async Task CreateServer_RateLimited_ThrowsAndCreatesNothing()
    {
        var harness = new ProviderHarness();
        harness.Cloud.Override = request => request.Method == HttpMethod.Post && request.Path == "/v1/compute/instances"
            ? FakeContabo.Error(HttpStatusCode.TooManyRequests)
            : null;

        var exception = await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.Equal(ContaboApiFailureKind.RateLimited, exception.Kind);
        Assert.Empty(harness.Cloud.Instances);
    }

    /// <summary>
    /// A platform that cannot be reached before the order throws, so the service stays pending, and nothing is ordered.
    /// </summary>
    [Fact]
    public async Task CreateServer_PlatformUnreachable_ThrowsBeforeAnyOrder()
    {
        var harness = new ProviderHarness();
        harness.Cloud.DropAnswer = request => request.Path == "/v1/compute/instances";

        var exception = await Assert.ThrowsAsync<ContaboApiException>(
            () => harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.Equal(ContaboApiFailureKind.Unreachable, exception.Kind);
        Assert.Equal(0, harness.Cloud.Orders);
        Assert.DoesNotContain("api.contabo.com", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A plan, an image, a name or a location the plugin cannot use is refused before anything is ordered.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <param name="image">The image id.</param>
    /// <param name="name">The name.</param>
    /// <param name="location">The location.</param>
    /// <param name="reason">The reason expected.</param>
    [Theory]
    [InlineData("V999", FakeContabo.UbuntuImage, "web-0142", null, PanelRefusalReason.PackageUnknown)]
    [InlineData("V153", "not-a-uuid", "web-0142", null, PanelRefusalReason.ImageUnknown)]
    [InlineData("V153", "00000000-0000-4000-8000-000000000001", "web-0142", null, PanelRefusalReason.ImageUnknown)]
    [InlineData("V153", FakeContabo.UbuntuImage, " web-0142", null, PanelRefusalReason.NameInvalid)]
    [InlineData("V153", FakeContabo.UbuntuImage, "web-0142", "Mars", PanelRefusalReason.Other)]
    [InlineData("V153", FakeContabo.UbuntuImage, "web-0142", "US-east", PanelRefusalReason.Other)]
    public async Task CreateServer_UnusableInput_IsRefusedWithoutAnOrder(
        string plan,
        string image,
        string name,
        string? location,
        PanelRefusalReason reason)
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateServerAsync(
            ProviderHarness.Create(name: name, plan: plan, image: image, location: location),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(reason, result.Reason);
        Assert.Equal(0, harness.Cloud.Orders);
    }

    /// <summary>
    /// A location the host chose from the catalogue is the region the order names.
    /// </summary>
    [Fact]
    public async Task CreateServer_ListedLocation_OrdersInThatRegion()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(location: "SIN"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal("SIN", Assert.Single(harness.Cloud.Instances.Values).Region);
    }

    /// <summary>
    /// A period setting other than 1, 12 or 24 months is refused before anything is ordered.
    /// </summary>
    [Fact]
    public async Task CreateServer_InvalidPeriodSetting_IsRefused()
    {
        var harness = new ProviderHarness(period: "6");

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Equal(0, harness.Cloud.Orders);
    }

    /// <summary>
    /// A root password the vendor's policy refuses is answered PasswordRejected and nothing is ordered.
    /// </summary>
    [Fact]
    public async Task CreateServer_PasswordRefusedByPolicy_IsPasswordRejected()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(password: "short"), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PasswordRejected, result.Reason);
        Assert.Equal(0, harness.Cloud.Orders);
    }

    /// <summary>
    /// An SSH key is stored as an ssh secret and the order names its id.
    /// </summary>
    [Fact]
    public async Task CreateServer_WithSshKey_SendsTheKeySecret()
    {
        var harness = new ProviderHarness();

        await harness.Provider.CreateServerAsync(ProviderHarness.Create(sshKey: ProviderHarness.SampleKey), CancellationToken.None);

        var key = harness.Cloud.Secrets.Values.Single(s => s.Type == "ssh");
        Assert.Equal(ProviderHarness.SampleKey, key.Value);
        Assert.Equal(new[] { key.Id }, Assert.Single(harness.Cloud.Instances.Values).SshKeySecrets);
    }

    /// <summary>
    /// A Windows image is installed with the administrator user, which is what Contabo allows on Windows.
    /// </summary>
    [Fact]
    public async Task CreateServer_WindowsImage_UsesTheAdministratorUser()
    {
        var harness = new ProviderHarness();

        await harness.Provider.CreateServerAsync(ProviderHarness.Create(image: FakeContabo.WindowsImage), CancellationToken.None);

        Assert.Equal("administrator", Assert.Single(harness.Cloud.Instances.Values).DefaultUser);
    }

    /// <summary>
    /// Neither the root password, the SSH key nor any credential appears in a log line or in the printed result.
    /// </summary>
    [Fact]
    public async Task CreateServer_Secrets_NeverReachALogOrAResult()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateServerAsync(
            ProviderHarness.Create(sshKey: ProviderHarness.SampleKey),
            CancellationToken.None);

        var text = harness.Everything(result, result.Value);
        Assert.DoesNotContain(ProviderHarness.SamplePassword, text, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeContabo.ClientSecret, text, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeContabo.ApiPassword, text, StringComparison.Ordinal);
        Assert.DoesNotContain("access-token-SAMPLE", text, StringComparison.Ordinal);
    }
}
