using System.Globalization;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// Names the keys of the plugin store that hold the marks of an instance. A key is 1 to 200 characters of letters,
/// digits, <c>.</c>, <c>-</c>, <c>_</c> and <c>:</c>, which these keys keep to.
/// </summary>
public static class ContaboMarkKeys
{
    /// <summary>
    /// The start of every key; the store is the plugin's own, so no plugin id is needed.
    /// </summary>
    public const string Prefix = "instance:";

    /// <summary>
    /// The value stored under a key whose mark is set. The mark is the key's presence, so the text only has to be non empty.
    /// </summary>
    public const string SetValue = "1";

    /// <summary>
    /// The word of the suspended mark in a key.
    /// </summary>
    private const string SuspendedWord = "suspended";

    /// <summary>
    /// Builds the key that holds one mark of one instance. Contabo instance ids are unique across the platform, so the id
    /// alone tells instances apart, whichever account they belong to.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>The key.</returns>
    /// <exception cref="InvalidOperationException">The mark is a value this code does not handle.</exception>
    public static string For(long id, ContaboMark mark)
    {
        var word = mark switch
        {
            ContaboMark.Suspended => SuspendedWord,
            _ => throw new InvalidOperationException("The mark is a value this code does not handle."),
        };
        return Prefix + id.ToString(CultureInfo.InvariantCulture) + ":" + word;
    }
}
