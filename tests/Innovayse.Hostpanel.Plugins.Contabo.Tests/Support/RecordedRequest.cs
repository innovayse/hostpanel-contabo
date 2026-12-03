namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

/// <summary>
/// One request the plugin sent to the fake Contabo, captured for assertions.
/// </summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Scheme">The scheme of the address, <c>https</c> or <c>http</c>.</param>
/// <param name="Host">The host the request was addressed to.</param>
/// <param name="Port">The port the request was addressed to.</param>
/// <param name="Path">The absolute path.</param>
/// <param name="Query">The query arguments, names and values decoded.</param>
/// <param name="Body">The body as sent (JSON, or the form of a token request); empty when there was none.</param>
/// <param name="Authorization">The authorization header as sent; empty when the request carried none.</param>
/// <param name="RequestId">The <c>x-request-id</c> header as sent, or <see langword="null"/> when it was missing.</param>
internal sealed record RecordedRequest(
    HttpMethod Method,
    string Scheme,
    string Host,
    int Port,
    string Path,
    IReadOnlyDictionary<string, string> Query,
    string Body,
    string Authorization,
    string? RequestId);
