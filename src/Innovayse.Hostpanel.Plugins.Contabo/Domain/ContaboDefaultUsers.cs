namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The administrative user an installation creates. The API documents <c>root</c> and <c>admin</c> for Linux and BSD and
/// <c>admin</c> and <c>administrator</c> for Windows, and defaults to <c>admin</c>; the host hands out a root password,
/// so the plugin asks for <c>root</c>, or <c>administrator</c> on Windows.
/// </summary>
public static class ContaboDefaultUsers
{
    /// <summary>
    /// The user of a Linux or BSD installation.
    /// </summary>
    public const string Root = "root";

    /// <summary>
    /// The user of a Windows installation.
    /// </summary>
    public const string Administrator = "administrator";

    /// <summary>
    /// The operating system type the API writes for Windows images.
    /// </summary>
    private const string WindowsType = "Windows";

    /// <summary>
    /// Chooses the user for an image.
    /// </summary>
    /// <param name="osType">The <c>osType</c> of the image.</param>
    /// <returns><see cref="Administrator"/> for Windows, otherwise <see cref="Root"/>.</returns>
    public static string For(string osType)
    {
        return string.Equals(osType, WindowsType, StringComparison.OrdinalIgnoreCase) ? Administrator : Root;
    }
}
