using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// Names the secrets the plugin keeps in the Contabo secrets store for a service. Contabo takes a root password and an SSH
/// key only as the id of a stored secret, so the plugin stores them under a name derived from the host's service id,
/// writes the value again on every create, rebuild and reset, and deletes them when the service is terminated.
/// </summary>
public static class ContaboSecretNames
{
    /// <summary>
    /// The start of every secret name the plugin writes.
    /// </summary>
    private const string Prefix = "hostpanel-service-";

    /// <summary>
    /// The end of the name of the root password secret.
    /// </summary>
    private const string PasswordSuffix = "-root-password";

    /// <summary>
    /// The end of the name of the SSH key secret.
    /// </summary>
    private const string SshKeySuffix = "-ssh-key";

    /// <summary>
    /// Names the root password secret of a service.
    /// </summary>
    /// <param name="serviceId">The host's service id.</param>
    /// <returns>The secret name.</returns>
    public static string RootPassword(int serviceId)
    {
        return Prefix + serviceId.ToString(CultureInfo.InvariantCulture) + PasswordSuffix;
    }

    /// <summary>
    /// Names the SSH key secret of a service.
    /// </summary>
    /// <param name="serviceId">The host's service id.</param>
    /// <returns>The secret name.</returns>
    public static string SshKey(int serviceId)
    {
        return Prefix + serviceId.ToString(CultureInfo.InvariantCulture) + SshKeySuffix;
    }
}
