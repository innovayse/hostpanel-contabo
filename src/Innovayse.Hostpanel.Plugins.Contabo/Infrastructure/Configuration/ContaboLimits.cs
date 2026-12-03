namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;

/// <summary>
/// How much of an answer the plugin reads and for how long. An answer that is larger than the size limit, or that is
/// not complete when the deadline passes, is thrown, so a platform or a proxy that is slow or endless cannot hold a
/// worker.
/// </summary>
/// <param name="Deadline">The longest a call may take from sending the request to reading the last byte of the answer.</param>
/// <param name="MaxBodyBytes">The most bytes of an answer the plugin reads.</param>
/// <param name="MaxPages">The most pages of one listing the plugin reads before it treats the listing as endless.</param>
internal sealed record ContaboLimits(TimeSpan Deadline, int MaxBodyBytes, int MaxPages)
{
    /// <summary>
    /// The seconds a call may take.
    /// </summary>
    private const int DeadlineSeconds = 30;

    /// <summary>
    /// The size of an answer the plugin reads at most, in bytes (4 MiB).
    /// </summary>
    private const int BodyBytes = 4 * 1024 * 1024;

    /// <summary>
    /// The most pages of one listing.
    /// </summary>
    private const int Pages = 1000;

    /// <summary>
    /// Gets the limits a provider uses.
    /// </summary>
    public static ContaboLimits Default { get; } = new(TimeSpan.FromSeconds(DeadlineSeconds), BodyBytes, Pages);
}
