using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The <c>_pagination</c> member of a listing. The API types its members as numbers, so they are read as such.
/// </summary>
/// <param name="Size">The number of items per page.</param>
/// <param name="TotalElements">The number of items in all.</param>
/// <param name="TotalPages">The number of pages.</param>
/// <param name="Page">The number of this page.</param>
internal sealed record ContaboPaginationWire(
    [property: JsonPropertyName("size")] double? Size,
    [property: JsonPropertyName("totalElements")] double? TotalElements,
    [property: JsonPropertyName("totalPages")] double? TotalPages,
    [property: JsonPropertyName("page")] double? Page);
