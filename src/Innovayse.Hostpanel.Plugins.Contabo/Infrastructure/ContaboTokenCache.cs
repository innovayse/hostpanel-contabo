using System.Collections.Concurrent;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure;

/// <summary>
/// Keeps the access token of each account in memory until shortly before it expires, so a token is requested once per
/// lifetime and not on every call. It lives as long as the provider and holds nothing but tokens, keyed by a hash of the
/// credentials; nothing is written to disk or to the host's store.
/// </summary>
internal sealed class ContaboTokenCache
{
    /// <summary>
    /// How long before its expiry a token is no longer handed out, so a call never starts with a token that runs out on
    /// the way.
    /// </summary>
    public static readonly TimeSpan Margin = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The most accounts whose tokens are kept; beyond it the cache starts afresh, so a host with endless distinct
    /// credentials cannot grow it without bound.
    /// </summary>
    private const int MaxEntries = 1000;

    /// <summary>
    /// The tokens, keyed by the hash of the credentials they were issued for.
    /// </summary>
    private readonly ConcurrentDictionary<string, ContaboAccessToken> _tokens = new(StringComparer.Ordinal);

    /// <summary>
    /// Finds a token that can still be used.
    /// </summary>
    /// <param name="key">The hash of the credentials.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The token, or <see langword="null"/> when there is none or it is about to expire.</returns>
    public ContaboAccessToken? Find(string key, DateTimeOffset now)
    {
        return _tokens.TryGetValue(key, out var token) && token.UsableUntil > now ? token : null;
    }

    /// <summary>
    /// Keeps a token.
    /// </summary>
    /// <param name="key">The hash of the credentials.</param>
    /// <param name="token">The token.</param>
    public void Keep(string key, ContaboAccessToken token)
    {
        if (_tokens.Count >= MaxEntries)
        {
            _tokens.Clear();
        }

        _tokens[key] = token;
    }

    /// <summary>
    /// Forgets a token the platform no longer accepts, unless another call has already replaced it.
    /// </summary>
    /// <param name="key">The hash of the credentials.</param>
    /// <param name="token">The token that was refused.</param>
    public void Forget(string key, ContaboAccessToken token)
    {
        _ = _tokens.TryRemove(new KeyValuePair<string, ContaboAccessToken>(key, token));
    }
}
