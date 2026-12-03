using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// Reads and writes the provisioning reference of a virtual server: the Contabo instance id as decimal digits.
/// </summary>
public static class ContaboReferences
{
    /// <summary>
    /// The longest reference the plugin reads, in characters; a 64-bit id has at most 19 digits.
    /// </summary>
    private const int MaxDigits = 19;

    /// <summary>
    /// Writes the reference of an instance.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <returns>The reference.</returns>
    public static string Format(long id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Reads a reference the host kept. Only plain decimal digits of a positive id are accepted, so a reference can never
    /// add a path segment or a query to an address.
    /// </summary>
    /// <param name="reference">The reference, or <see langword="null"/>.</param>
    /// <returns>The instance id, or <see langword="null"/> when the reference is not one this plugin wrote.</returns>
    public static long? Parse(string? reference)
    {
        if (string.IsNullOrEmpty(reference) || reference.Length > MaxDigits || !reference.All(char.IsAsciiDigit))
        {
            return null;
        }

        var parsed = long.TryParse(reference, NumberStyles.None, CultureInfo.InvariantCulture, out var id);
        return parsed && id > 0 ? id : null;
    }
}
