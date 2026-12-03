using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;

/// <summary>
/// The marks the plugin keeps about an instance, outside Contabo: that the host suspended it. They live in the host's
/// plugin store, which only this plugin writes. A store that cannot be reached throws, so the host retries.
/// </summary>
public interface IContaboMarks
{
    /// <summary>
    /// Tells whether a mark is set on an instance.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the mark is set.</returns>
    Task<bool> IsSetAsync(long id, ContaboMark mark, CancellationToken ct);

    /// <summary>
    /// Sets or clears a mark. Setting a mark that is set, and clearing one that is not, change nothing.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="present"><see langword="true"/> to set the mark, <see langword="false"/> to clear it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the store holds the new state.</returns>
    Task SetAsync(long id, ContaboMark mark, bool present, CancellationToken ct);
}
