using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /v1/compute/instances/{instanceId}/actions/resetPassword</c>.
/// </summary>
/// <param name="RootPassword">The id of the root password secret.</param>
internal sealed record ContaboResetPasswordWire([property: JsonPropertyName("rootPassword")] long RootPassword);
