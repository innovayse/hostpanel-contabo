using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure;

/// <summary>
/// One call to the API, described before it is sent.
/// </summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Operation">The label of the call, one of <c>ContaboOperations</c>, used in log lines and exception messages.</param>
/// <param name="Path">The path below the root.</param>
/// <param name="Query">The query arguments in clear text.</param>
/// <param name="Body">The JSON text sent as the body, or <see langword="null"/> for none. It can hold a secret value.</param>
internal sealed record ContaboCall(
    HttpMethod Method,
    string Operation,
    string Path,
    IReadOnlyList<KeyValuePair<string, string>> Query,
    string? Body)
{
    /// <summary>
    /// Describes a read.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root.</param>
    /// <param name="query">The query arguments.</param>
    /// <returns>The call.</returns>
    public static ContaboCall Get(string operation, string path, IReadOnlyList<KeyValuePair<string, string>> query)
    {
        return new ContaboCall(HttpMethod.Get, operation, path, query, null);
    }

    /// <summary>
    /// Describes a call that starts something and sends no body.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root.</param>
    /// <returns>The call.</returns>
    public static ContaboCall Post(string operation, string path)
    {
        return new ContaboCall(HttpMethod.Post, operation, path, [], null);
    }

    /// <summary>
    /// Describes a call that creates or starts something and sends a body.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static ContaboCall Post<TBody>(string operation, string path, TBody body)
        where TBody : class
    {
        return new ContaboCall(HttpMethod.Post, operation, path, [], Serialize(body));
    }

    /// <summary>
    /// Describes a call that replaces something, the reinstall.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static ContaboCall Put<TBody>(string operation, string path, TBody body)
        where TBody : class
    {
        return new ContaboCall(HttpMethod.Put, operation, path, [], Serialize(body));
    }

    /// <summary>
    /// Describes a call that changes members of something.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static ContaboCall Patch<TBody>(string operation, string path, TBody body)
        where TBody : class
    {
        return new ContaboCall(HttpMethod.Patch, operation, path, [], Serialize(body));
    }

    /// <summary>
    /// Describes a call that deletes something.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root.</param>
    /// <returns>The call.</returns>
    public static ContaboCall Delete(string operation, string path)
    {
        return new ContaboCall(HttpMethod.Delete, operation, path, [], null);
    }

    /// <summary>
    /// Describes the call without its body, which can hold a secret value.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"ContaboCall {{ Method = {Method}, Operation = {Operation} }}";
    }

    /// <summary>
    /// Writes a body as the JSON text the platform reads, by the type the caller names.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The JSON text.</returns>
    private static string Serialize<TBody>(TBody body)
        where TBody : class
    {
        return JsonSerializer.Serialize(body, ContaboJson.Options);
    }
}
