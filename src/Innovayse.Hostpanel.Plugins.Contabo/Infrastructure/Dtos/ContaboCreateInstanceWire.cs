using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /v1/compute/instances</c>. The root password and the SSH key travel as ids of stored secrets, as
/// the API requires, never as values.
/// </summary>
/// <param name="ImageId">The image to install.</param>
/// <param name="ProductId">The product id.</param>
/// <param name="Region">The region slug.</param>
/// <param name="SshKeys">The ids of the SSH key secrets, or <see langword="null"/> to send none.</param>
/// <param name="RootPassword">The id of the root password secret.</param>
/// <param name="Period">The initial contract period in months.</param>
/// <param name="DisplayName">The display name.</param>
/// <param name="DefaultUser">The administrative user to create.</param>
internal sealed record ContaboCreateInstanceWire(
    [property: JsonPropertyName("imageId")] string ImageId,
    [property: JsonPropertyName("productId")] string ProductId,
    [property: JsonPropertyName("region")] string Region,
    [property: JsonPropertyName("sshKeys"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<long>? SshKeys,
    [property: JsonPropertyName("rootPassword")] long RootPassword,
    [property: JsonPropertyName("period")] int Period,
    [property: JsonPropertyName("displayName")] string DisplayName,
    [property: JsonPropertyName("defaultUser")] string DefaultUser);
