using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// A page of images, or the answer of a read of one image, whose <c>data</c> is an array of one.
/// </summary>
/// <param name="Pagination">The paging figures; <see langword="null"/> for the read of one image.</param>
/// <param name="Data">The images.</param>
internal sealed record ContaboImagesWire(
    [property: JsonPropertyName("_pagination")] ContaboPaginationWire? Pagination,
    [property: JsonPropertyName("data")] IReadOnlyList<ContaboImageWire>? Data);
