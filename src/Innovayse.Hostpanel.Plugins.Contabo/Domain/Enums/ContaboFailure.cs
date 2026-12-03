namespace Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

/// <summary>
/// The final answers of Contabo that the plugin turns into an outcome instead of an exception. Every other answer (a rate
/// limit, a server error, any other client error, an answer that is not Contabo's own) leaves the result unknown and is
/// thrown. Each is recognised only when the error body repeats the HTTP status in its <c>statusCode</c> member. The
/// values start at 1.
/// </summary>
public enum ContaboFailure
{
    /// <summary>
    /// The platform has no such resource: HTTP 404.
    /// </summary>
    NotFound = 1,

    /// <summary>
    /// The credentials are invalid or the API user may not do this: HTTP 401 or 403, or a token endpoint that refused
    /// the credentials.
    /// </summary>
    AccessDenied = 2,

    /// <summary>
    /// HTTP 402: the platform refused because the request needs an additional paid service. Nothing was ordered.
    /// </summary>
    PaymentRequired = 3,

    /// <summary>
    /// HTTP 400: the platform refused the request as malformed. Nothing was changed.
    /// </summary>
    Rejected = 4,
}
