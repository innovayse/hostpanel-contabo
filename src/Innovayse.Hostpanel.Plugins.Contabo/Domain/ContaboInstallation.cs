namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// What an installation writes to a disk, on a create and on a reinstall.
/// </summary>
/// <param name="ImageId">The image to install.</param>
/// <param name="RootPasswordSecretId">The id of the stored secret that holds the root password.</param>
/// <param name="SshKeySecretId">The id of the stored secret that holds a public SSH key, or <see langword="null"/> for none.</param>
/// <param name="DefaultUser">The administrative user to create, one of <see cref="ContaboDefaultUsers"/>.</param>
public sealed record ContaboInstallation(string ImageId, long RootPasswordSecretId, long? SshKeySecretId, string DefaultUser);
