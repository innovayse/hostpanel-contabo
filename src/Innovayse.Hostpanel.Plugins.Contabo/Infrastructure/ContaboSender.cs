using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure;

/// <summary>
/// Sends one call on the client the host's transport provides and reads its answer, within the limits of
/// <see cref="ContaboLimits"/>, which <see cref="PluginHttp"/> keeps: a deadline for the headers and again for the body,
/// and a size for the body.
/// </summary>
/// <remarks>
/// <para>
/// Authentication. Every call carries a bearer token from the OAuth2 password grant the Contabo documentation describes.
/// A token is kept in the <see cref="ContaboTokenCache"/> until shortly before it expires; a cached token the API refuses
/// with 401 is forgotten and the call is sent once more with a fresh one. A token endpoint that refuses the credentials
/// with its own OAuth2 error answer is a final <see cref="ContaboFailure.AccessDenied"/>.
/// </para>
/// <para>
/// Every API request carries a fresh <c>x-request-id</c>, a version 4 UUID, as the API requires. It identifies the one
/// request for the vendor's support and is not an idempotency key, so it is never reused.
/// </para>
/// <para>
/// An error answer is decided from its HTTP status and the status its body repeats alone
/// (<see cref="ContaboErrors.Classify"/>): a clear, final refusal comes back as a failure, everything else (a rate limit, a
/// server error, any other client error, a redirect, an answer from another address, a body that is not the platform's
/// JSON, an answer that is too large or too slow, a platform that cannot be reached) is thrown as a
/// <see cref="ContaboApiException"/> that has a kind and no inner exception. It logs the label of the call and the HTTP
/// status, and nothing the platform said.
/// </para>
/// </remarks>
internal sealed class ContaboSender
{
    /// <summary>
    /// The media type the plugin asks the platform to answer in and sends.
    /// </summary>
    private const string JsonMediaType = "application/json";

    /// <summary>
    /// The client from the host's transport; the host owns its connection pool.
    /// </summary>
    private readonly HttpClient _client;

    /// <summary>
    /// Sends a request under a deadline and reads a body up to a limit.
    /// </summary>
    private readonly PluginHttp _http;

    /// <summary>
    /// Where the API and the token endpoint answer, and the credentials.
    /// </summary>
    private readonly ContaboEndpoint _endpoint;

    /// <summary>
    /// Structured logger; it never receives a credential, a token, a body or the platform's text.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// How much of an answer is read and for how long.
    /// </summary>
    private readonly ContaboLimits _limits;

    /// <summary>
    /// The clock a token's lifetime is measured on.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// The tokens of the accounts, shared by every call of the provider.
    /// </summary>
    private readonly ContaboTokenCache _tokens;

    /// <summary>
    /// Initializes the sender.
    /// </summary>
    /// <param name="http">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the platform answers and the credentials.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    /// <param name="time">The clock the deadline of a call and a token's lifetime are measured on.</param>
    /// <param name="tokens">The tokens of the accounts.</param>
    public ContaboSender(
        HttpClient http,
        ContaboEndpoint endpoint,
        ILogger logger,
        ContaboLimits limits,
        TimeProvider time,
        ContaboTokenCache tokens)
    {
        _client = http;
        _http = new PluginHttp(time);
        _endpoint = endpoint;
        _logger = logger;
        _limits = limits;
        _time = time;
        _tokens = tokens;
    }

    /// <summary>
    /// Sends a call whose answer carries nothing the caller needs.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a clear, final refusal.</returns>
    /// <exception cref="ContaboApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ContaboResult> SendAsync(ContaboCall call, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(call, ct);
        return exchange.Failure is { } failure ? ContaboResult.Fail(failure) : ContaboResult.Accept();
    }

    /// <summary>
    /// Sends a call and reads the JSON it answers.
    /// </summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer, or a clear, final refusal.</returns>
    /// <exception cref="ContaboApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ContaboResult<TWire>> SendAsync<TWire>(ContaboCall call, CancellationToken ct)
        where TWire : class
    {
        var exchange = await ExchangeAsync(call, ct);
        return exchange.Failure is { } failure
            ? ContaboResult<TWire>.Fail(failure)
            : ContaboResult<TWire>.Accept(Read<TWire>(call.Operation, exchange.Value));
    }

    /// <summary>
    /// Reads the status the body of an error answer repeats.
    /// </summary>
    /// <param name="text">The body, which may be anything: a proxy can answer in its own words.</param>
    /// <returns>The status, or <see langword="null"/> when the body is not the platform's error shape.</returns>
    private static int? ReadErrorStatus(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<ContaboErrorWire>(text, ContaboJson.Options)?.StatusCode;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Tells whether the body of an error answer of the token endpoint is an OAuth2 error answer.
    /// </summary>
    /// <param name="text">The body.</param>
    /// <returns><see langword="true"/> when it names an OAuth2 error code.</returns>
    private static bool IsOAuthError(string text)
    {
        try
        {
            return !string.IsNullOrEmpty(JsonSerializer.Deserialize<ContaboTokenErrorWire>(text, ContaboJson.Options)?.Error);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Reads the JSON of a successful answer.
    /// </summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="operation">The label of the call it answers.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The deserialized answer.</returns>
    /// <exception cref="ContaboApiException">The body is not the expected JSON.</exception>
    private static TWire Read<TWire>(string operation, ContaboReply reply)
        where TWire : class
    {
        try
        {
            return JsonSerializer.Deserialize<TWire>(reply.Text, ContaboJson.Options)
                ?? throw new ContaboApiException(
                    ContaboApiFailureKind.Unexpected,
                    operation,
                    reply.Status,
                    "the answer is empty");
        }
        catch (JsonException)
        {
            throw new ContaboApiException(
                ContaboApiFailureKind.Unexpected,
                operation,
                reply.Status,
                "the answer is not the expected JSON");
        }
    }

    /// <summary>
    /// Turns a fault of the HTTP helper into the plugin's own exception. This is the one place the faults are mapped.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/> when no answer had arrived.</param>
    /// <param name="exception">The fault; it holds no address, and nothing of it is logged.</param>
    /// <returns>The exception to throw.</returns>
    /// <exception cref="InvalidOperationException">The fault is a value this code does not handle.</exception>
    private static ContaboApiException Translate(string operation, HttpStatusCode? status, PluginHttpException exception)
    {
        switch (exception.Fault)
        {
            case PluginHttpFault.TooLarge:
                return Unexpected(operation, status, "the answer is larger than the plugin reads");
            case PluginHttpFault.UnexpectedHost:
                return Unexpected(operation, status, "the answer did not come from the platform's address");
            case PluginHttpFault.TimedOut:
                return new ContaboApiException(
                    ContaboApiFailureKind.TimedOut,
                    operation,
                    "the platform did not answer within the deadline");
            case PluginHttpFault.Transport:
                return new ContaboApiException(
                    ContaboApiFailureKind.Unreachable,
                    operation,
                    "the platform could not be reached");
            default:
                throw new InvalidOperationException("Unknown HTTP fault.");
        }
    }

    /// <summary>
    /// Builds the exception for a fault that concerns an answer, naming its HTTP status when there is one.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/>.</param>
    /// <param name="problem">The short problem.</param>
    /// <returns>The exception.</returns>
    private static ContaboApiException Unexpected(string operation, HttpStatusCode? status, string problem)
    {
        return status is { } code
            ? new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, code, problem)
            : new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, problem);
    }

    /// <summary>
    /// Sends a call with a token, and once more with a fresh token when a cached one is refused.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer of a success, or a clear, final refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    private async Task<ContaboResult<ContaboReply>> ExchangeAsync(ContaboCall call, CancellationToken ct)
    {
        var cached = _tokens.Find(_endpoint.CacheKey, _time.GetUtcNow());
        var token = cached ?? await RequestTokenAsync(ct);
        if (token is null)
        {
            return ContaboResult<ContaboReply>.Fail(ContaboFailure.AccessDenied);
        }

        var reply = await SendOnceAsync(call, token, ct);
        if (reply.Status == HttpStatusCode.Unauthorized && cached is not null)
        {
            // The platform can revoke a token before its stated expiry; the cached one is dropped and the call repeated
            // once with a token issued now, so a revoked token costs one round trip and never a refusal.
            _tokens.Forget(_endpoint.CacheKey, cached);
            token = await RequestTokenAsync(ct);
            if (token is null)
            {
                return ContaboResult<ContaboReply>.Fail(ContaboFailure.AccessDenied);
            }

            reply = await SendOnceAsync(call, token, ct);
        }

        return Classify(call.Operation, reply);
    }

    /// <summary>
    /// Requests a token with the credentials and keeps it for its lifetime.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The token, or <see langword="null"/> when the token endpoint refused the credentials.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown, or the answer holds no usable token.</exception>
    private async Task<ContaboAccessToken?> RequestTokenAsync(CancellationToken ct)
    {
        const string operation = ContaboOperations.Token;
        using var message = new HttpRequestMessage(HttpMethod.Post, _endpoint.TokenAddress);
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        message.Content = _endpoint.TokenForm();
        var reply = await ReadAsync(operation, message, _endpoint.TokenAddress, ct);
        if (!IsSuccess(reply.Status))
        {
            if (reply.Status is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized && IsOAuthError(reply.Text))
            {
                _logger.LogWarning("Contabo refused the API credentials (HTTP {Status}).", (int)reply.Status);
                return null;
            }

            throw new ContaboApiException(ContaboErrors.KindOf(reply.Status), operation, reply.Status, "unexpected answer");
        }

        var wire = Read<ContaboTokenWire>(operation, reply);
        if (string.IsNullOrEmpty(wire.AccessToken) || wire.AccessToken.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            throw new ContaboApiException(
                ContaboApiFailureKind.Unexpected,
                operation,
                reply.Status,
                "the answer holds no usable token");
        }

        var now = _time.GetUtcNow();
        var lifetime = TimeSpan.FromSeconds(wire.ExpiresIn ?? 0);
        var token = new ContaboAccessToken(wire.AccessToken, now + lifetime - ContaboTokenCache.Margin);

        // A token whose lifetime is unknown or shorter than the margin is used for this call only and never cached.
        if (token.UsableUntil > now)
        {
            _tokens.Keep(_endpoint.CacheKey, token);
        }

        return token;
    }

    /// <summary>
    /// Sends one API request signed with a token and a fresh request id, and reads the whole answer.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="token">The token.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer, whatever its status.</returns>
    /// <exception cref="ContaboApiException">The answer is a redirect, from another address, too large or too slow, or the platform could not be reached.</exception>
    private async Task<ContaboReply> SendOnceAsync(ContaboCall call, ContaboAccessToken token, CancellationToken ct)
    {
        using var message = new HttpRequestMessage(call.Method, _endpoint.Resolve(call.Path, call.Query));
        message.Headers.Authorization = token.Authorization();
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        message.Headers.Add(ContaboHeaders.RequestId, Guid.NewGuid().ToString(ContaboHeaders.RequestIdFormat));
        if (call.Body is { } body)
        {
            message.Content = new StringContent(body, Encoding.UTF8, JsonMediaType);
        }

        return await ReadAsync(call.Operation, message, _endpoint.BaseAddress, ct);
    }

    /// <summary>
    /// Sends a request and reads the whole answer within the limits, making sure it is no redirect and came from the
    /// expected address. The transport the host provides may follow redirects, so the address the answer finally came
    /// from is checked.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="message">The request.</param>
    /// <param name="expected">The address the answer must come from.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer, whatever its status.</returns>
    /// <exception cref="ContaboApiException">The answer is a redirect, from another address, too large or too slow, or the platform could not be reached.</exception>
    private async Task<ContaboReply> ReadAsync(
        string operation,
        HttpRequestMessage message,
        Uri expected,
        CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(_client, message, _limits.Deadline, ct);
        }
        catch (PluginHttpException exception)
        {
            throw Translate(operation, null, exception);
        }

        using (response)
        {
            if (response.StatusCode is >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest)
            {
                throw Unexpected(operation, response.StatusCode, "the platform answered with a redirect");
            }

            try
            {
                PluginHttp.EnsureFinalHost(response, expected);
                var bytes = await _http.ReadBoundedAsync(response, _limits.MaxBodyBytes, _limits.Deadline, ct);
                return new ContaboReply(response.StatusCode, Encoding.UTF8.GetString(bytes));
            }
            catch (PluginHttpException exception)
            {
                throw Translate(operation, response.StatusCode, exception);
            }
        }
    }

    /// <summary>
    /// Tells whether a status is a success.
    /// </summary>
    /// <param name="status">The status.</param>
    /// <returns><see langword="true"/> for 200 to 299.</returns>
    private static bool IsSuccess(HttpStatusCode status)
    {
        return status is >= HttpStatusCode.OK and < HttpStatusCode.MultipleChoices;
    }

    /// <summary>
    /// Classifies an answer of the API: a success, a clear and final refusal, or an outcome that is unknown.
    /// </summary>
    /// <param name="operation">The label of the call it answers.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The answer of a success, or a clear, final refusal.</returns>
    /// <exception cref="ContaboApiException">The answer is not a clear refusal.</exception>
    private ContaboResult<ContaboReply> Classify(string operation, ContaboReply reply)
    {
        if (IsSuccess(reply.Status))
        {
            return ContaboResult<ContaboReply>.Accept(reply);
        }

        if (ContaboErrors.Classify(reply.Status, ReadErrorStatus(reply.Text)) is { } failure)
        {
            _logger.LogWarning("Contabo {Operation} was refused (HTTP {Status}).", operation, (int)reply.Status);
            return ContaboResult<ContaboReply>.Fail(failure);
        }

        throw new ContaboApiException(ContaboErrors.KindOf(reply.Status), operation, reply.Status, "unexpected answer");
    }
}
