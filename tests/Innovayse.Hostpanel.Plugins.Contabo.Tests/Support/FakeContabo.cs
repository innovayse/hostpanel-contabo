using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

/// <summary>
/// A small Contabo written from its API documentation (<c>https://api.contabo.com/api-v1.yaml</c>): the OAuth2 token
/// endpoint, instances, images, data centres and secrets, kept in memory, with the shapes of the documented answers
/// (<see cref="ContaboSamples"/>). It records every request. A test can force any answer through <see cref="Override"/>,
/// and can make the platform carry out a request and then lose its answer through <see cref="DropAnswer"/>, which is how
/// a timeout after a paid order is simulated.
/// </summary>
internal sealed partial class FakeContabo : HttpMessageHandler
{
    /// <summary>The OAuth2 client id the fake accepts; synthetic.</summary>
    public const string ClientId = "INT-0000001";

    /// <summary>The OAuth2 client secret the fake accepts; synthetic.</summary>
    public const string ClientSecret = "client-secret-SAMPLE-4f1c";

    /// <summary>The API user the fake accepts; synthetic.</summary>
    public const string ApiUser = "operator@example.test";

    /// <summary>The API password the fake accepts; synthetic.</summary>
    public const string ApiPassword = "Api-pass-SAMPLE-8812";

    /// <summary>The id of the Ubuntu image the fake lists.</summary>
    public const string UbuntuImage = "afecbb85-e2fc-46f0-9684-b46b1faf00bb";

    /// <summary>The id of the Windows image the fake lists.</summary>
    public const string WindowsImage = "3f184ab8-a600-4e7c-8c9b-3413e21a3752";

    /// <summary>The path of the token endpoint.</summary>
    private const string TokenPath = "/auth/realms/contabo/protocol/openid-connect/token";

    /// <summary>The products the fake sells.</summary>
    private static readonly string[] Products = ["V153", "V154", "V8"];

    /// <summary>The number the next instance gets.</summary>
    private long _nextInstance = 100;

    /// <summary>The number the next secret gets.</summary>
    private long _nextSecret = 1;

    /// <summary>The number the next token gets.</summary>
    private int _nextToken = 1;

    /// <summary>Gets the instances by id.</summary>
    public Dictionary<long, FakeInstance> Instances { get; } = [];

    /// <summary>Gets the secrets by id.</summary>
    public Dictionary<long, FakeSecret> Secrets { get; } = [];

    /// <summary>Gets every request, in order.</summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>Gets the tokens the fake accepts now.</summary>
    public HashSet<string> ValidTokens { get; } = [];

    /// <summary>Gets how many tokens the fake has issued.</summary>
    public int TokensIssued { get; private set; }

    /// <summary>Gets or sets the lifetime the token endpoint states, in seconds.</summary>
    public int TokenLifetimeSeconds { get; set; } = 300;

    /// <summary>Gets or sets the status a new instance has right after its order.</summary>
    public string StatusAfterOrder { get; set; } = "running";

    /// <summary>Gets or sets the most items the fake puts on a page, whatever the request asks for.</summary>
    public int PageLimit { get; set; } = 100;

    /// <summary>
    /// Gets or sets a function that may answer a request in place of the fake, or return <see langword="null"/> to let it
    /// through.
    /// </summary>
    public Func<RecordedRequest, HttpResponseMessage?>? Override { get; set; }

    /// <summary>
    /// Gets or sets a function that picks requests the fake carries out and whose answer it then loses, as a broken
    /// connection would.
    /// </summary>
    public Func<RecordedRequest, bool>? DropAnswer { get; set; }

    /// <summary>
    /// Gets the orders the fake has taken.
    /// </summary>
    public int Orders => Requests.Count(r => r.Method == HttpMethod.Post && r.Path == "/v1/compute/instances");

    /// <summary>
    /// Adds an instance, as if it had been ordered earlier.
    /// </summary>
    /// <param name="displayName">The display name.</param>
    /// <param name="status">The status word.</param>
    /// <param name="productId">The product id.</param>
    /// <returns>The instance.</returns>
    public FakeInstance Add(string displayName = "web-0142", string status = "running", string productId = "V153")
    {
        var instance = new FakeInstance(_nextInstance++, displayName, productId, "EU", status) { ImageId = UbuntuImage };
        Instances[instance.Id] = instance;
        return instance;
    }

    /// <summary>
    /// Adds a secret, as if it had been stored earlier.
    /// </summary>
    /// <param name="name">The secret name.</param>
    /// <param name="type">The kind.</param>
    /// <param name="value">The value.</param>
    /// <returns>The secret.</returns>
    public FakeSecret AddSecret(string name, string type = "password", string value = "Old-pass-1234!!")
    {
        var secret = new FakeSecret(_nextSecret++, name, type, value);
        Secrets[secret.Id] = secret;
        return secret;
    }

    /// <summary>
    /// Makes every issued token invalid, as a revocation on the vendor's side would.
    /// </summary>
    public void RevokeTokens()
    {
        ValidTokens.Clear();
    }

    /// <summary>
    /// Builds an answer with a JSON body.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="json">The body.</param>
    /// <returns>The answer.</returns>
    public static HttpResponseMessage Json(HttpStatusCode status, string json)
    {
        return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    /// <summary>
    /// Builds the documented error answer of the API, whose body repeats the status.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="message">The message; the plugin must never read it.</param>
    /// <returns>The answer.</returns>
    public static HttpResponseMessage Error(HttpStatusCode status, string message = "Request refused")
    {
        return Json(status, JsonSerializer.Serialize(new { statusCode = (int)status, message }));
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var uri = request.RequestUri ?? throw new InvalidOperationException("A request without an address.");
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
        var recorded = new RecordedRequest(
            request.Method,
            uri.Scheme,
            uri.Host,
            uri.Port,
            uri.AbsolutePath,
            ParseQuery(uri.Query),
            body,
            request.Headers.Authorization?.ToString() ?? string.Empty,
            request.Headers.TryGetValues("x-request-id", out var ids) ? ids.Single() : null);
        Requests.Add(recorded);

        if (Override?.Invoke(recorded) is { } forced)
        {
            forced.RequestMessage = request;
            return forced;
        }

        var answer = Answer(recorded);
        answer.RequestMessage = request;
        if (DropAnswer?.Invoke(recorded) == true)
        {
            throw new HttpRequestException("connection reset by api.contabo.com:443");
        }

        return answer;
    }

    /// <summary>
    /// Reads a query string.
    /// </summary>
    /// <param name="query">The query with its leading question mark, or empty.</param>
    /// <returns>The arguments, decoded.</returns>
    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            result[Uri.UnescapeDataString(parts[0])] = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
        }

        return result;
    }

    /// <summary>A pattern for an instance path with an optional action.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^/v1/compute/instances/(\\d+)(/actions/(\\w+)|/cancel)?$", RegexOptions.CultureInvariant)]
    private static partial Regex InstancePath();

    /// <summary>A pattern for an image path.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^/v1/compute/images/([0-9a-fA-F-]+)$", RegexOptions.CultureInvariant)]
    private static partial Regex ImagePath();

    /// <summary>A pattern for a secret path.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^/v1/secrets/(\\d+)$", RegexOptions.CultureInvariant)]
    private static partial Regex SecretPath();

    /// <summary>A version 4 UUID, the shape the API requires of <c>x-request-id</c>.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-4[0-9A-Fa-f]{3}-[89abAB][0-9a-fA-F]{3}-[0-9a-fA-F]{12}$", RegexOptions.CultureInvariant)]
    public static partial Regex RequestIdPattern();

    /// <summary>
    /// Answers a request the way the platform would.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Answer(RecordedRequest request)
    {
        if (request.Host == "auth.contabo.com" && request.Path == TokenPath)
        {
            return Token(request);
        }

        if (request.Host != "api.contabo.com")
        {
            return new HttpResponseMessage(HttpStatusCode.BadGateway);
        }

        if (request.RequestId is null || !RequestIdPattern().IsMatch(request.RequestId))
        {
            return Error(HttpStatusCode.BadRequest, "x-request-id is required");
        }

        var token = request.Authorization.StartsWith("Bearer ", StringComparison.Ordinal) ? request.Authorization[7..] : null;
        if (token is null || !ValidTokens.Contains(token))
        {
            return Error(HttpStatusCode.Unauthorized, "Unauthorized");
        }

        return Route(request);
    }

    /// <summary>
    /// Answers the token endpoint: the password grant with the four credentials.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The token, or the OAuth2 error answer.</returns>
    private HttpResponseMessage Token(RecordedRequest request)
    {
        var form = ParseQuery(request.Body.Replace('+', ' '));
        var valid = request.Method == HttpMethod.Post
            && form.GetValueOrDefault("grant_type") == "password"
            && form.GetValueOrDefault("client_id") == ClientId
            && form.GetValueOrDefault("client_secret") == ClientSecret
            && form.GetValueOrDefault("username") == ApiUser
            && form.GetValueOrDefault("password") == ApiPassword;
        if (!valid)
        {
            return Json(HttpStatusCode.Unauthorized, ContaboSamples.TokenError);
        }

        TokensIssued++;
        var token = "access-token-SAMPLE-" + (_nextToken++).ToString(CultureInfo.InvariantCulture);
        ValidTokens.Add(token);
        return Json(HttpStatusCode.OK, ContaboSamples.TokenAnswer(token, TokenLifetimeSeconds));
    }

    /// <summary>
    /// Routes an authenticated API request.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Route(RecordedRequest request)
    {
        var path = request.Path;
        var method = request.Method;
        if (path == "/v1/compute/instances")
        {
            return method == HttpMethod.Get ? ListInstances(request) : CreateInstance(request);
        }

        if (InstancePath().Match(path) is { Success: true } instanceMatch)
        {
            var id = long.Parse(instanceMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            if (!Instances.TryGetValue(id, out var instance))
            {
                return Error(HttpStatusCode.NotFound, "Entry Instance not found by instanceId: " + id);
            }

            if (instanceMatch.Groups[2].Value == "/cancel")
            {
                instance.CancelDate = "2027-01-31";
                return Json(HttpStatusCode.Created, ContaboSamples.CancelAnswer(instance.Id, instance.CancelDate));
            }

            if (instanceMatch.Groups[3].Success)
            {
                return Act(instance, instanceMatch.Groups[3].Value, request);
            }

            if (method == HttpMethod.Put)
            {
                return Reinstall(instance, request);
            }

            return Json(HttpStatusCode.OK, ContaboSamples.InstanceEnvelope(instance));
        }

        if (path == "/v1/compute/images")
        {
            return Json(HttpStatusCode.OK, ContaboSamples.ImageList(Page(request), PageLimit));
        }

        if (ImagePath().Match(path) is { Success: true } imageMatch)
        {
            var image = ContaboSamples.Images.FirstOrDefault(i => i.Id == imageMatch.Groups[1].Value);
            return image is null
                ? Error(HttpStatusCode.NotFound, "Entry Image not found")
                : Json(HttpStatusCode.OK, ContaboSamples.ImageEnvelope(image));
        }

        if (path == "/v1/data-centers")
        {
            return Json(HttpStatusCode.OK, ContaboSamples.DataCenterList());
        }

        if (path == "/v1/secrets")
        {
            return method == HttpMethod.Get ? ListSecrets(request) : CreateSecret(request);
        }

        if (SecretPath().Match(path) is { Success: true } secretMatch)
        {
            var id = long.Parse(secretMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            if (!Secrets.TryGetValue(id, out var secret))
            {
                return Error(HttpStatusCode.NotFound, "Entry Secret not found");
            }

            if (method == HttpMethod.Delete)
            {
                Secrets.Remove(id);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            using var patch = JsonDocument.Parse(request.Body);
            secret.Value = patch.RootElement.GetProperty("value").GetString() ?? string.Empty;
            return Json(HttpStatusCode.OK, ContaboSamples.SecretEnvelope(secret));
        }

        return Error(HttpStatusCode.NotFound, "No route");
    }

    /// <summary>
    /// Reads the page number of a listing.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The page, 1 when none is named.</returns>
    private static int Page(RecordedRequest request)
    {
        return request.Query.TryGetValue("page", out var page) ? int.Parse(page, CultureInfo.InvariantCulture) : 1;
    }

    /// <summary>
    /// Lists the instances, filtered by display name when the request names one.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The page.</returns>
    private HttpResponseMessage ListInstances(RecordedRequest request)
    {
        var all = Instances.Values.OrderBy(i => i.Id).AsEnumerable();
        if (request.Query.TryGetValue("displayName", out var name))
        {
            // The vendor documents no exact match, so the fake matches by containment, as a search would.
            all = all.Where(i => i.DisplayName.Contains(name, StringComparison.OrdinalIgnoreCase));
        }

        var size = Math.Min(PageLimit, request.Query.TryGetValue("size", out var s) ? int.Parse(s, CultureInfo.InvariantCulture) : 10);
        return Json(HttpStatusCode.OK, ContaboSamples.InstanceList(all.ToList(), Page(request), size));
    }

    /// <summary>
    /// Takes an order.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The documented answer of a create, or a refusal.</returns>
    private HttpResponseMessage CreateInstance(RecordedRequest request)
    {
        using var document = JsonDocument.Parse(request.Body);
        var root = document.RootElement;
        var product = root.GetProperty("productId").GetString() ?? string.Empty;
        var secret = root.GetProperty("rootPassword").GetInt64();
        if (!Products.Contains(product) || !Secrets.ContainsKey(secret))
        {
            return Error(HttpStatusCode.BadRequest, "Bad request");
        }

        var instance = new FakeInstance(
            _nextInstance++,
            root.GetProperty("displayName").GetString() ?? string.Empty,
            product,
            root.GetProperty("region").GetString() ?? string.Empty,
            StatusAfterOrder)
        {
            ImageId = root.GetProperty("imageId").GetString(),
            RootPasswordSecret = secret,
            SshKeySecrets = root.TryGetProperty("sshKeys", out var keys) ? keys.EnumerateArray().Select(k => k.GetInt64()).ToArray() : [],
            DefaultUser = root.GetProperty("defaultUser").GetString(),
            Period = root.GetProperty("period").GetInt32(),
        };
        Instances[instance.Id] = instance;
        return Json(HttpStatusCode.Created, ContaboSamples.CreatedAnswer(instance));
    }

    /// <summary>
    /// Carries out an action on an instance.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <param name="action">The action word.</param>
    /// <param name="request">The request.</param>
    /// <returns>The documented answer of an action.</returns>
    private HttpResponseMessage Act(FakeInstance instance, string action, RecordedRequest request)
    {
        switch (action)
        {
            case "start":
                instance.Status = "running";
                break;
            case "stop":
                instance.Status = "stopped";
                break;
            case "restart":
                instance.Restarts++;
                break;
            case "resetPassword":
                using (var document = JsonDocument.Parse(request.Body))
                {
                    instance.RootPasswordSecret = document.RootElement.GetProperty("rootPassword").GetInt64();
                }

                instance.PasswordResets++;
                break;
            default:
                return Error(HttpStatusCode.NotFound, "No route");
        }

        return Json(HttpStatusCode.Created, ContaboSamples.ActionAnswer(instance.Id, action));
    }

    /// <summary>
    /// Reinstalls an instance.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <param name="request">The request.</param>
    /// <returns>The documented answer of a reinstall.</returns>
    private HttpResponseMessage Reinstall(FakeInstance instance, RecordedRequest request)
    {
        using var document = JsonDocument.Parse(request.Body);
        var root = document.RootElement;
        instance.ImageId = root.GetProperty("imageId").GetString();
        instance.RootPasswordSecret = root.GetProperty("rootPassword").GetInt64();
        instance.DefaultUser = root.GetProperty("defaultUser").GetString();
        instance.Reinstalls++;
        return Json(HttpStatusCode.OK, ContaboSamples.ReinstallAnswer(instance.Id));
    }

    /// <summary>
    /// Lists the secrets, filtered by name containment.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The page.</returns>
    private HttpResponseMessage ListSecrets(RecordedRequest request)
    {
        var all = Secrets.Values.OrderBy(s => s.Id).AsEnumerable();
        if (request.Query.TryGetValue("name", out var name))
        {
            all = all.Where(s => s.Name.Contains(name, StringComparison.Ordinal));
        }

        return Json(HttpStatusCode.OK, ContaboSamples.SecretList(all.ToList()));
    }

    /// <summary>
    /// Stores a secret, refusing a password that does not meet the documented policy.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The documented answer, or a 400 refusal.</returns>
    private HttpResponseMessage CreateSecret(RecordedRequest request)
    {
        using var document = JsonDocument.Parse(request.Body);
        var root = document.RootElement;
        var value = root.GetProperty("value").GetString() ?? string.Empty;
        var type = root.GetProperty("type").GetString() ?? string.Empty;
        if (type == "password" && value.Length < 8)
        {
            return Error(HttpStatusCode.BadRequest, "value must match the password policy");
        }

        var secret = AddSecret(root.GetProperty("name").GetString() ?? string.Empty, type, value);
        return Json(HttpStatusCode.Created, ContaboSamples.SecretEnvelope(secret));
    }
}
