using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The initial contract period of a new instance, in months. The API documents 1, 12 and 24 and bills the whole period:
/// a cancellation ends the contract at the end of it, not on the day it is sent.
/// </summary>
public static class ContaboPeriods
{
    /// <summary>
    /// The period an empty setting stands for, in months; the API's own default.
    /// </summary>
    public const int Default = 1;

    /// <summary>
    /// The periods the API accepts, in months.
    /// </summary>
    private static readonly int[] Allowed = [1, 12, 24];

    /// <summary>
    /// Reads the period setting.
    /// </summary>
    /// <param name="text">The setting, or <see langword="null"/> when it is not set.</param>
    /// <returns>The period in months, <see cref="Default"/> for an empty setting, or <see langword="null"/> for any other value.</returns>
    public static int? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Default;
        }

        var parsed = int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var months);
        return parsed && Allowed.Contains(months) ? months : null;
    }
}
