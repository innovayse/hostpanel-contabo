namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /v1/compute/instances/{instanceId}/cancel</c>. The API requires a body whose only member,
/// <c>cancelDate</c>, is optional; the plugin leaves it out, so the contract ends at the earliest date the vendor allows.
/// </summary>
internal sealed record ContaboCancelWire;
