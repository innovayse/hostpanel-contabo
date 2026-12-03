using Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// Reads an instance until it shows a wanted state or the time of <see cref="ContaboPolling.Limit"/> has passed on the
/// clock. The platform accepts a power action before it has carried it out, so the answer of the action alone does not
/// say the instance has reached the state.
/// </summary>
internal sealed class ContaboStateWait
{
    /// <summary>
    /// The clock the pauses and the limit are measured on.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// Initializes the wait.
    /// </summary>
    /// <param name="time">The clock the pauses and the limit are measured on.</param>
    public ContaboStateWait(TimeProvider time)
    {
        _time = time;
    }

    /// <summary>
    /// Reads the instance until it reaches the wanted state.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="id">The instance id.</param>
    /// <param name="reached">Tells whether a read instance is in the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the state was seen, <see langword="false"/> when the time ran out first.</returns>
    /// <exception cref="ContaboApiException">
    /// A read left the outcome unknown, or the platform refused a read of the instance it had just accepted an action for.
    /// </exception>
    public async Task<bool> UntilAsync(
        IContaboApi api,
        long id,
        Func<ContaboInstance, bool> reached,
        CancellationToken ct)
    {
        var deadline = _time.GetUtcNow() + ContaboPolling.Limit;
        while (true)
        {
            var read = await api.GetInstanceAsync(id, ct);
            if (read.Failure is not null)
            {
                throw new ContaboApiException(
                    ContaboApiFailureKind.Unexpected,
                    "the instance could not be read while its power state changed");
            }

            if (reached(read.Value))
            {
                return true;
            }

            if (_time.GetUtcNow() + ContaboPolling.Interval > deadline)
            {
                return false;
            }

            await Task.Delay(ContaboPolling.Interval, _time, ct);
        }
    }
}
