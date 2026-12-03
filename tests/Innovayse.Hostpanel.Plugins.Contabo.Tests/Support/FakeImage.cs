namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

/// <summary>
/// One image the fake Contabo lists.
/// </summary>
/// <param name="Id">The image id.</param>
/// <param name="Name">The display name.</param>
/// <param name="OsType">The operating system type.</param>
internal sealed record FakeImage(string Id, string Name, string OsType);
