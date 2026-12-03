namespace Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

/// <summary>
/// The power actions the plugin sends. The values are fixed.
/// </summary>
public enum ContaboPowerAction
{
    /// <summary><c>actions/start</c>: power on; nothing happens to an instance that is already on.</summary>
    Start = 1,

    /// <summary>
    /// <c>actions/stop</c>: power off at once, like pulling the plug; nothing happens to an instance that is already off.
    /// The graceful <c>actions/shutdown</c> is not used, because a guest may ignore it and the host needs the server off.
    /// </summary>
    Stop = 2,

    /// <summary><c>actions/restart</c>: restart.</summary>
    Restart = 3,
}
