namespace Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

/// <summary>
/// The facts the plugin keeps about an instance in the host's plugin store, because Contabo has no field for them. The
/// values are fixed.
/// </summary>
public enum ContaboMark
{
    /// <summary>
    /// The host suspended the instance: it is stopped and a client may neither start nor change it.
    /// </summary>
    Suspended = 1,
}
