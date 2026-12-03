namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// A Contabo data centre as <c>GET /v1/data-centers</c> lists it.
/// </summary>
/// <param name="RegionSlug">The slug of the region the data centre belongs to, for example <c>EU</c>.</param>
/// <param name="RegionName">The display name of the region, for example <c>European Union</c>.</param>
/// <param name="HostsServers">Whether the data centre lists the <c>VPS</c> or the <c>VDS</c> capability.</param>
public sealed record ContaboDataCenter(string RegionSlug, string RegionName, bool HostsServers);
