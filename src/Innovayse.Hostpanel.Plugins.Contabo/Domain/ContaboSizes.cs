namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// Converts the sizes Contabo reports into bytes. The API names the unit MB without saying whether it is decimal; the
/// plugin reads it as a binary megabyte, see the README.
/// </summary>
public static class ContaboSizes
{
    /// <summary>
    /// Bytes in one megabyte as the plugin reads the API's figures.
    /// </summary>
    private const long BytesPerMegabyte = 1024L * 1024;

    /// <summary>
    /// Converts a size in megabytes into bytes.
    /// </summary>
    /// <param name="megabytes">The size, or <see langword="null"/> when the platform did not report it.</param>
    /// <returns>The size in bytes, or <see langword="null"/> for a missing, negative or non finite figure.</returns>
    public static long? FromMegabytes(double? megabytes)
    {
        if (megabytes is not { } value || !double.IsFinite(value) || value < 0)
        {
            return null;
        }

        return (long)Math.Round(value * BytesPerMegabyte, MidpointRounding.AwayFromZero);
    }
}
