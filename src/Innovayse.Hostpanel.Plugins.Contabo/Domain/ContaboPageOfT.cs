namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// One page of a listing, as the API pages them by number.
/// </summary>
/// <typeparam name="T">The kind of item listed.</typeparam>
/// <param name="Items">The items of the page.</param>
/// <param name="Page">The number of the page, starting at 1.</param>
/// <param name="TotalPages">How many pages the listing has.</param>
/// <param name="TotalElements">How many items the listing has in all.</param>
public sealed record ContaboPage<T>(IReadOnlyList<T> Items, int Page, int TotalPages, int TotalElements)
{
    /// <summary>
    /// Gets whether a page follows this one.
    /// </summary>
    public bool HasNext => Page < TotalPages;
}
