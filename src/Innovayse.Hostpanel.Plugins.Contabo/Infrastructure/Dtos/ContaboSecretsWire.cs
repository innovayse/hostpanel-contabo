using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// A page of secrets, or the answer of a create, whose <c>data</c> is an array of one.
/// </summary>
/// <param name="Pagination">The paging figures; <see langword="null"/> for the answer of a create.</param>
/// <param name="Data">The secrets.</param>
internal sealed record ContaboSecretsWire(
    [property: JsonPropertyName("_pagination")] ContaboPaginationWire? Pagination,
    [property: JsonPropertyName("data")] IReadOnlyList<ContaboSecretWire>? Data);
