namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// How long the plugin waits for a power change to show, and how often it reads the instance meanwhile. Both are measured
/// on the injected clock, reads included.
/// </summary>
public static class ContaboPolling
{
    /// <summary>
    /// The pause between two reads of an instance whose power state is changing.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The longest the plugin waits for a power change before it answers <c>Pending</c> and lets the host repeat the call.
    /// </summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);
}
