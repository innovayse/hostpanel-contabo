using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.Contabo.Application;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests;

/// <summary>
/// The shipped <c>plugin.json</c>: it must read as the SDK's manifest and agree with the code.
/// </summary>
public sealed class PluginManifestTests
{
    /// <summary>
    /// Reads the manifest the way the SDK types describe it: camelCase names matched exactly, numbers read from numbers
    /// only, enum names in any case.
    /// </summary>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>
    /// Loads the manifest as written in the repository.
    /// </summary>
    /// <returns>The manifest.</returns>
    /// <exception cref="InvalidOperationException">The text is not a manifest.</exception>
    private static PluginManifest Load()
    {
        return JsonSerializer.Deserialize<PluginManifest>(RepositoryFiles.ReadManifestText(), Options)
            ?? throw new InvalidOperationException("plugin.json is empty.");
    }

    /// <summary>
    /// The manifest declares version 2, a provisioning plugin owned by Innovayse, and the id the provider names.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresAV2ProvisioningPlugin()
    {
        var manifest = Load();

        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.Provisioning, manifest.Type);
        Assert.Equal(ContaboProvisioningProvider.PluginId, manifest.Id);
        Assert.Equal("contabo", manifest.Id);
        Assert.Equal("Innovayse", manifest.Author);
        Assert.Equal("1.0", manifest.SdkVersion);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The manifest promises the virtual server, the listing, the location and the scheduled terminate capabilities and a well formed server module.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheImplementedCapabilities()
    {
        var manifest = Load();

        Assert.Equal(
            new[]
            {
                PluginCapabilities.VirtualServer,
                PluginCapabilities.VirtualServerList,
                PluginCapabilities.VirtualServerLocations,
                PluginCapabilities.VirtualServerScheduledTerminate,
            },
            manifest.Capabilities.ToArray());
        Assert.Equal(new[] { "contabo" }, manifest.ServerModules.ToArray());
        Assert.Empty(PluginServerModules.Validate(manifest.ServerModules));
    }

    /// <summary>
    /// The capabilities the plugin does not implement are not declared: the console (the API has no call that opens one),
    /// snapshots, backups and the firewall.
    /// </summary>
    [Fact]
    public void Manifest_DoesNotDeclareWhatIsNotImplemented()
    {
        var capabilities = Load().Capabilities.ToArray();

        Assert.DoesNotContain(PluginCapabilities.VirtualServerConsole, capabilities);
        Assert.DoesNotContain(PluginCapabilities.VirtualServerSnapshots, capabilities);
        Assert.DoesNotContain(PluginCapabilities.VirtualServerBackups, capabilities);
        Assert.DoesNotContain(PluginCapabilities.VirtualServerFirewall, capabilities);
        Assert.False(typeof(IVirtualServerSnapshotPlugin).IsAssignableFrom(typeof(ContaboProvisioningProvider)));
    }

    /// <summary>
    /// The server form asks for the OAuth2 client id in the account id field, which is where the plugin reads it.
    /// </summary>
    [Fact]
    public void Manifest_LabelsTheAccountIdFieldAsTheClientId()
    {
        Assert.Equal("OAuth2 client id", Load().ServerAccountIdLabel);
    }

    /// <summary>
    /// The plugin needs a host that knows the 3.19.0 contract (the location catalogue), which is what the manifest asks for.
    /// </summary>
    [Fact]
    public void Manifest_AsksForAHostThatKnowsSdk319()
    {
        Assert.Equal("0.12.0", Load().MinHostVersion);
    }

    /// <summary>
    /// The entry point names the provider class, which implements exactly the interfaces the capabilities promise.
    /// </summary>
    [Fact]
    public void Manifest_EntryPointIsTheVirtualServerProvider()
    {
        var type = typeof(ContaboProvisioningProvider).Assembly.GetType(Load().EntryPoint);

        Assert.Equal(typeof(ContaboProvisioningProvider), type);
        Assert.True(typeof(IVirtualServerListPlugin).IsAssignableFrom(type));
        Assert.True(typeof(IVirtualServerLocationPlugin).IsAssignableFrom(type));
        Assert.True(typeof(IVirtualServerScheduledTerminatePlugin).IsAssignableFrom(type));
        Assert.True(typeof(IProvisioningPlugin).IsAssignableFrom(type));
        Assert.False(typeof(IProvisioningPanelPlugin).IsAssignableFrom(type));
    }

    /// <summary>
    /// The provider has the one public constructor the host activates.
    /// </summary>
    [Fact]
    public void Provider_HasOnePublicConstructorThatTakesTheConfigurationAndTheTransport()
    {
        var constructor = Assert.Single(typeof(ContaboProvisioningProvider).GetConstructors());

        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType.Name == "IConfiguration");
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IPanelTransport));
    }

    /// <summary>
    /// The plugin declares the region and period settings under the keys the code reads, and no secret setting: the
    /// credentials live in the encrypted fields of the server record.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheSettingsTheCodeReads()
    {
        var settings = Load().GetSettings();

        Assert.Equal(new[] { ContaboConfigKeys.Region, ContaboConfigKeys.Period }, settings.Select(s => s.Key).ToArray());
        Assert.All(settings, s => Assert.Equal(PluginSettingType.Text, s.Type));
    }

    /// <summary>
    /// The manifest version equals the assembly version.
    /// </summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(ContaboProvisioningProvider).Assembly.GetName().Version;

        Assert.NotNull(assemblyVersion);
        Assert.Equal(
            Version.Parse(Load().Version),
            new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build));
    }

    /// <summary>
    /// The manifest the build copies beside the plugin is the one written in the repository.
    /// </summary>
    [Fact]
    public void Manifest_CopiedBesideTheAssembly_IsTheRepositoryManifest()
    {
        var copied = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "plugin.json"));

        Assert.Equal(RepositoryFiles.ReadManifestText(), copied);
    }
}
