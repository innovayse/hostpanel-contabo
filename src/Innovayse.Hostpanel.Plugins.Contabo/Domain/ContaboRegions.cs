namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The regions a Contabo instance can be created in: the values the API documents for the <c>region</c> member of a
/// create. A data centre listing can name other regions (object storage ones, for example); only these can take a server.
/// </summary>
public static class ContaboRegions
{
    /// <summary>
    /// The region a create uses when the platform is given none, as the API documents it.
    /// </summary>
    public const string Default = "EU";

    /// <summary>
    /// Gets every region slug a create accepts, exactly as the API writes them.
    /// </summary>
    public static IReadOnlyList<string> All { get; } =
        ["EU", "US-central", "US-east", "US-west", "SIN", "UK", "AUS", "JPN", "IND"];

    /// <summary>
    /// Tells whether a slug is a region a create accepts. The comparison is exact, as the API's enumeration is.
    /// </summary>
    /// <param name="slug">The slug.</param>
    /// <returns><see langword="true"/> for one of <see cref="All"/>.</returns>
    public static bool IsKnown(string? slug)
    {
        return slug is not null && All.Contains(slug, StringComparer.Ordinal);
    }
}
