namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;

/// <summary>
/// The names of the query arguments the plugin sends, as the Contabo API documentation names them.
/// </summary>
internal static class ContaboQuery
{
    /// <summary>
    /// The page number of a listing, starting at 1.
    /// </summary>
    public const string Page = "page";

    /// <summary>
    /// The number of items per page.
    /// </summary>
    public const string Size = "size";

    /// <summary>
    /// The display name filter of the instance listing.
    /// </summary>
    public const string DisplayName = "displayName";

    /// <summary>
    /// The name filter of the secret listing.
    /// </summary>
    public const string Name = "name";

    /// <summary>
    /// The type filter of the secret listing.
    /// </summary>
    public const string Type = "type";

    /// <summary>
    /// The number of items a page of a full listing holds.
    /// </summary>
    public const int ListingPageSize = 100;
}
