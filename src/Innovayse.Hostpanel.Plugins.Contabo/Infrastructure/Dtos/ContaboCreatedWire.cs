using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// One entry of the <c>data</c> of the answer of <c>POST /v1/compute/instances</c>; only the id is read.
/// </summary>
/// <param name="InstanceId">The id of the new instance.</param>
internal sealed record ContaboCreatedWire([property: JsonPropertyName("instanceId")] long InstanceId);
