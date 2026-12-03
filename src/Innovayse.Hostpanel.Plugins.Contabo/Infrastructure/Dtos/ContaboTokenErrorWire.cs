using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The error answer of the OAuth2 token endpoint: the standard OAuth2 <c>error</c> code. Its description is never read.
/// </summary>
/// <param name="Error">The error code, for example <c>invalid_grant</c>, or <see langword="null"/> when the body has none.</param>
internal sealed record ContaboTokenErrorWire([property: JsonPropertyName("error")] string? Error);
