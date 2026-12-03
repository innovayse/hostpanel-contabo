using System.Net;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure;

/// <summary>
/// An answer of the platform, read completely within the limits.
/// </summary>
/// <param name="Status">The HTTP status.</param>
/// <param name="Text">The body; empty for an answer without one. Never logged.</param>
internal sealed record ContaboReply(HttpStatusCode Status, string Text)
{
    /// <summary>
    /// Describes the answer without its body, which may hold a token or a secret value.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"ContaboReply {{ Status = {(int)Status}, Text = *** }}";
    }
}
