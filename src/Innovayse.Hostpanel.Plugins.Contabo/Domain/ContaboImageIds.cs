namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The shape of a Contabo image id: a UUID. An id of any other shape is refused before it reaches an address, so it can
/// never add a path segment or a query.
/// </summary>
public static class ContaboImageIds
{
    /// <summary>
    /// The format of a UUID with hyphens and no braces.
    /// </summary>
    private const string CanonicalFormat = "D";

    /// <summary>
    /// Tells whether an id is a UUID written with hyphens.
    /// </summary>
    /// <param name="imageId">The id the host sent.</param>
    /// <returns><see langword="true"/> for a well formed id.</returns>
    public static bool IsWellFormed(string? imageId)
    {
        return Guid.TryParseExact(imageId, CanonicalFormat, out _);
    }
}
