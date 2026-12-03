namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The id the platform gave a resource it created or holds: an instance or a secret.
/// </summary>
/// <param name="Value">The id, a positive number.</param>
public sealed record ContaboId(long Value);
