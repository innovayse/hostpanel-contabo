namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The rules for the name the host chose for a server, which the plugin writes as the instance's display name and looks
/// up before every create. Contabo does not keep display names unique, so the name is only a key because the host keeps
/// it unique.
/// </summary>
public static class ContaboNames
{
    /// <summary>
    /// The longest display name the API accepts, in characters.
    /// </summary>
    public const int MaxLength = 255;

    /// <summary>
    /// Tells whether a name can be written as a display name and found again exactly.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>
    /// <see langword="true"/> for 1 to <see cref="MaxLength"/> characters with no control character and no white space at
    /// either end, which the platform might trim and so break the exact lookup.
    /// </returns>
    public static bool IsValid(string? name)
    {
        return !string.IsNullOrEmpty(name)
            && name.Length <= MaxLength
            && name.Trim().Length == name.Length
            && !name.Any(char.IsControl);
    }
}
