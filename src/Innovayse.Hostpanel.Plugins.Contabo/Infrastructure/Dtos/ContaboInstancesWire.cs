using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// A page of instances, or the answer of a read of one instance, whose <c>data</c> is an array of one.
/// </summary>
/// <param name="Pagination">The paging figures; <see langword="null"/> for the read of one instance.</param>
/// <param name="Data">The instances.</param>
internal sealed record ContaboInstancesWire(
    [property: JsonPropertyName("_pagination")] ContaboPaginationWire? Pagination,
    [property: JsonPropertyName("data")] IReadOnlyList<ContaboInstanceWire>? Data);
