using System.Net;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;

/// <summary>
/// An answer or a state of Contabo that leaves the outcome of an operation unknown: a rate limit, a server error, any
/// client error that is not a clear refusal, an answer that is not the platform's JSON, an answer that is too large or
/// too slow, a platform that cannot be reached, or an instance that is not in a state the operation can start from. The
/// host treats the operation as unfinished and retries it. The <see cref="Kind"/> says which of these it was. The message
/// names the operation, the HTTP status and a short problem, and nothing else: no response body, no address, no
/// credential, no token and no name. The exception never carries an inner exception, because the message of a transport
/// fault holds the host and the port.
/// </summary>
public sealed class ContaboApiException : Exception
{
    /// <summary>
    /// Initializes the exception for a problem that has no single call or HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="problem">What was wrong, in words that carry no platform text and no caller value.</param>
    public ContaboApiException(ContaboApiFailureKind kind, string problem)
        : base($"Contabo: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for a problem with one call that has no single HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>get instance</c>.</param>
    /// <param name="problem">What was wrong, in words that carry no platform text and no caller value.</param>
    public ContaboApiException(ContaboApiFailureKind kind, string operation, string problem)
        : base($"Contabo {operation}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for an answer of the platform.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>get instance</c>.</param>
    /// <param name="httpStatus">The HTTP status the platform answered.</param>
    /// <param name="problem">What was wrong with the answer, in words that carry no platform text and no caller value.</param>
    public ContaboApiException(ContaboApiFailureKind kind, string operation, HttpStatusCode httpStatus, string problem)
        : base($"Contabo {operation} failed with HTTP {(int)httpStatus}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Gets why the outcome is unknown.
    /// </summary>
    public ContaboApiFailureKind Kind { get; }
}
