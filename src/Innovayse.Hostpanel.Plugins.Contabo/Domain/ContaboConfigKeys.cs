namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The setting keys of <c>plugin.json</c>, written once here and read by these names only.
/// </summary>
public static class ContaboConfigKeys
{
    /// <summary>
    /// The region new instances are created in when the host chooses no location, one of <see cref="ContaboRegions.All"/>.
    /// </summary>
    public const string Region = "region";

    /// <summary>
    /// The initial contract period of a new instance in months: 1, 12 or 24.
    /// </summary>
    public const string Period = "period";
}
