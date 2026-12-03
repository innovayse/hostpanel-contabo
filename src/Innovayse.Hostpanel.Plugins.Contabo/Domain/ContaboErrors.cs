using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// Decides what an error answer of Contabo means. The decision uses the HTTP status and the <c>statusCode</c> member of
/// the error body only, never the <c>message</c> text: the message can echo what the caller sent, and a refusal read from
/// such text could be forged by choosing a name. The body must repeat the HTTP status, which is what tells an answer of
/// Contabo from an answer of a proxy in front of it. An answer that is not one of the clear, final refusals below is not
/// classified, and the caller throws, so the host retries.
/// </summary>
public static class ContaboErrors
{
    /// <summary>
    /// Decides whether an error answer is one of the clear, final refusals.
    /// </summary>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <param name="bodyStatus">
    /// The <c>statusCode</c> member of the error body, or <see langword="null"/> when the body has none (for example the
    /// answer of a proxy).
    /// </param>
    /// <returns>The failure, or <see langword="null"/> when the answer is transient or unknown and the caller must throw.</returns>
    public static ContaboFailure? Classify(HttpStatusCode httpStatus, int? bodyStatus)
    {
        if (bodyStatus != (int)httpStatus)
        {
            return null;
        }

        return httpStatus switch
        {
            HttpStatusCode.NotFound => ContaboFailure.NotFound,
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => ContaboFailure.AccessDenied,
            HttpStatusCode.PaymentRequired => ContaboFailure.PaymentRequired,
            HttpStatusCode.BadRequest => ContaboFailure.Rejected,
            _ => null,
        };
    }

    /// <summary>
    /// Turns a failure into the reason the host shows.
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The refusal reason.</returns>
    /// <exception cref="ContaboApiException">
    /// <paramref name="failure"/> is <see cref="ContaboFailure.NotFound"/>: a missing resource is an outcome of its own
    /// where it is expected, and anywhere else it is an answer the plugin cannot act on.
    /// </exception>
    public static PanelRefusalReason ToRefusal(ContaboFailure failure)
    {
        return failure switch
        {
            ContaboFailure.AccessDenied => PanelRefusalReason.AccessDenied,
            ContaboFailure.PaymentRequired => PanelRefusalReason.Other,
            ContaboFailure.Rejected => PanelRefusalReason.Other,
            _ => throw new ContaboApiException(
                ContaboApiFailureKind.Unexpected,
                "the platform answered that a resource is missing where it was just read"),
        };
    }

    /// <summary>
    /// Decides why an error answer that is not a clear refusal leaves the outcome unknown.
    /// </summary>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <returns>
    /// <see cref="ContaboApiFailureKind.RateLimited"/> for 429, <see cref="ContaboApiFailureKind.ServerError"/> for 500
    /// and above, otherwise <see cref="ContaboApiFailureKind.Unexpected"/>.
    /// </returns>
    public static ContaboApiFailureKind KindOf(HttpStatusCode httpStatus)
    {
        return httpStatus switch
        {
            HttpStatusCode.TooManyRequests => ContaboApiFailureKind.RateLimited,
            >= HttpStatusCode.InternalServerError => ContaboApiFailureKind.ServerError,
            _ => ContaboApiFailureKind.Unexpected,
        };
    }
}
