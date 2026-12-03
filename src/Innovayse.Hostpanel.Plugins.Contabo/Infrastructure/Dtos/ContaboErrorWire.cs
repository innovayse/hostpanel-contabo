using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The error body of the API: the HTTP status it repeats. The <c>message</c> member is deliberately not mapped, so it is
/// never read.
/// </summary>
/// <param name="StatusCode">The status the body repeats, or <see langword="null"/> when it has none.</param>
internal sealed record ContaboErrorWire([property: JsonPropertyName("statusCode")] int? StatusCode);
