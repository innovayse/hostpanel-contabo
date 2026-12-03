using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// Turns a refusal of the platform into the answer the host reads, in one place: a missing instance is
/// <c>NotFound</c>, every other refusal carries the reason of <see cref="ContaboErrors.ToRefusal"/>.
/// </summary>
internal static class ContaboOutcomes
{
    /// <summary>
    /// Builds the answer of an operation that returns no value.
    /// </summary>
    /// <param name="failure">The refusal.</param>
    /// <returns>The answer.</returns>
    public static PanelActionResult Action(ContaboFailure failure)
    {
        return failure == ContaboFailure.NotFound
            ? PanelActionResult.NotFound()
            : PanelActionResult.Refused(ContaboErrors.ToRefusal(failure));
    }

    /// <summary>
    /// Builds the answer of an operation that returns a value.
    /// </summary>
    /// <typeparam name="T">The kind of value the operation answers.</typeparam>
    /// <param name="failure">The refusal.</param>
    /// <returns>The answer.</returns>
    public static ValueResult<T, PanelRefusalReason> Value<T>(ContaboFailure failure)
        where T : class
    {
        return failure == ContaboFailure.NotFound
            ? ValueResult<T, PanelRefusalReason>.NotFound()
            : ValueResult<T, PanelRefusalReason>.Refused(ContaboErrors.ToRefusal(failure));
    }
}
