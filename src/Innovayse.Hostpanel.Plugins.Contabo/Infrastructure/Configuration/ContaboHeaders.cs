namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;

/// <summary>
/// The request headers the Contabo API requires besides the authorization.
/// </summary>
internal static class ContaboHeaders
{
    /// <summary>
    /// The header every API request carries: a fresh version 4 UUID that identifies the single request for the vendor's
    /// support. The API documents it as required and gives it no other meaning; it is not an idempotency key.
    /// </summary>
    public const string RequestId = "x-request-id";

    /// <summary>
    /// The format a request id is written in: a UUID with hyphens.
    /// </summary>
    public const string RequestIdFormat = "D";
}
