using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The answer of <c>POST /v1/compute/instances</c>: a <c>data</c> array of one.
/// </summary>
/// <param name="Data">The created instance.</param>
internal sealed record ContaboCreatedEnvelopeWire([property: JsonPropertyName("data")] IReadOnlyList<ContaboCreatedWire>? Data);
