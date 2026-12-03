using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The body of <c>PUT /v1/compute/instances/{instanceId}</c>, the reinstall.
/// </summary>
/// <param name="ImageId">The image to install.</param>
/// <param name="SshKeys">The ids of the SSH key secrets, or <see langword="null"/> to send none.</param>
/// <param name="RootPassword">The id of the root password secret.</param>
/// <param name="DefaultUser">The administrative user to create.</param>
internal sealed record ContaboReinstallWire(
    [property: JsonPropertyName("imageId")] string ImageId,
    [property: JsonPropertyName("sshKeys"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<long>? SshKeys,
    [property: JsonPropertyName("rootPassword")] long RootPassword,
    [property: JsonPropertyName("defaultUser")] string DefaultUser);
