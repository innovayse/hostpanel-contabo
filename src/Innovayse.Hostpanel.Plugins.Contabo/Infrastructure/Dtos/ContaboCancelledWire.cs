using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// One entry of the <c>data</c> of the answer of a cancellation; only the date is read.
/// </summary>
/// <param name="CancelDate">The day the contract ends as <c>yyyy-MM-dd</c>.</param>
internal sealed record ContaboCancelledWire([property: JsonPropertyName("cancelDate")] string? CancelDate);
