using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The answer of <c>POST /v1/compute/instances/{instanceId}/cancel</c>: a <c>data</c> array of one.
/// </summary>
/// <param name="Data">The cancellation.</param>
internal sealed record ContaboCancelEnvelopeWire([property: JsonPropertyName("data")] IReadOnlyList<ContaboCancelledWire>? Data);
