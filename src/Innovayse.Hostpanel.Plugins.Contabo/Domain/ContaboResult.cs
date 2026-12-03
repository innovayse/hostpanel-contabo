using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// How Contabo answered a call that returns nothing: it did it, or it gave a clear, final refusal.
/// </summary>
/// <param name="Failure">Why the platform refused, or <see langword="null"/> when the call succeeded.</param>
public sealed record ContaboResult(ContaboFailure? Failure)
{
    /// <summary>
    /// Builds the answer for a call that succeeded.
    /// </summary>
    /// <returns>A result without a failure.</returns>
    public static ContaboResult Accept()
    {
        return new ContaboResult((ContaboFailure?)null);
    }

    /// <summary>
    /// Builds the answer for a refused call.
    /// </summary>
    /// <param name="failure">Why the platform refused.</param>
    /// <returns>A result carrying the failure.</returns>
    public static ContaboResult Fail(ContaboFailure failure)
    {
        return new ContaboResult(failure);
    }
}
