using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;

/// <summary>
/// The paths of the API calls the plugin makes, below the root of <c>api.contabo.com</c>, as the Contabo API
/// documentation names them. An id is written as digits or a validated UUID only, so no path can be extended by a value.
/// </summary>
internal static class ContaboPaths
{
    /// <summary>
    /// The instances: list and create.
    /// </summary>
    public const string Instances = "v1/compute/instances";

    /// <summary>
    /// The images: list.
    /// </summary>
    public const string Images = "v1/compute/images";

    /// <summary>
    /// The data centres: list.
    /// </summary>
    public const string DataCenters = "v1/data-centers";

    /// <summary>
    /// The secrets: list and create.
    /// </summary>
    public const string Secrets = "v1/secrets";

    /// <summary>
    /// The power action that starts an instance.
    /// </summary>
    public const string StartAction = "start";

    /// <summary>
    /// The power action that stops an instance at once.
    /// </summary>
    public const string StopAction = "stop";

    /// <summary>
    /// The power action that restarts an instance.
    /// </summary>
    public const string RestartAction = "restart";

    /// <summary>
    /// The action that sets the root password.
    /// </summary>
    public const string ResetPasswordAction = "resetPassword";

    /// <summary>
    /// Builds the path of one instance: read and reinstall.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <returns>The path.</returns>
    public static string Instance(long id)
    {
        return Instances + "/" + id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Builds the path of an action on an instance.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="action">The action, one of the action constants.</param>
    /// <returns>The path.</returns>
    public static string Action(long id, string action)
    {
        return Instance(id) + "/actions/" + action;
    }

    /// <summary>
    /// Builds the path that cancels the contract of an instance.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <returns>The path.</returns>
    public static string Cancel(long id)
    {
        return Instance(id) + "/cancel";
    }

    /// <summary>
    /// Builds the path of one image.
    /// </summary>
    /// <param name="imageId">The image id, a validated UUID.</param>
    /// <returns>The path.</returns>
    public static string Image(string imageId)
    {
        return Images + "/" + Uri.EscapeDataString(imageId);
    }

    /// <summary>
    /// Builds the path of one secret.
    /// </summary>
    /// <param name="id">The secret id.</param>
    /// <returns>The path.</returns>
    public static string Secret(long id)
    {
        return Secrets + "/" + id.ToString(CultureInfo.InvariantCulture);
    }
}
