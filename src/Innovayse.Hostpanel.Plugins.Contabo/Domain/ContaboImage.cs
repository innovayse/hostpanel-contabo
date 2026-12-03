namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// An image a Contabo instance can be installed from.
/// </summary>
/// <param name="Id">The image id, a UUID in its canonical form.</param>
/// <param name="Name">The display name.</param>
/// <param name="OsType">The operating system type the platform names, for example <c>Linux</c> or <c>Windows</c>.</param>
public sealed record ContaboImage(string Id, string Name, string OsType);
