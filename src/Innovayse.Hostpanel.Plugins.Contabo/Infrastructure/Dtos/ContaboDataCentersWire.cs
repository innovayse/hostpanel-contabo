using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// A page of data centres.
/// </summary>
/// <param name="Pagination">The paging figures.</param>
/// <param name="Data">The data centres.</param>
internal sealed record ContaboDataCentersWire(
    [property: JsonPropertyName("_pagination")] ContaboPaginationWire? Pagination,
    [property: JsonPropertyName("data")] IReadOnlyList<ContaboDataCenterWire>? Data);
