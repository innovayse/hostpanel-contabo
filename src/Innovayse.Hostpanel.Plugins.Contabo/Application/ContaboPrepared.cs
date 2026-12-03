using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// The installation a create or a rebuild prepared, with its secrets stored, or the refusal that stopped it before
/// anything was ordered or erased.
/// </summary>
internal sealed class ContaboPrepared
{
    /// <summary>
    /// The installation, or <see langword="null"/> for a refusal.
    /// </summary>
    private readonly ContaboInstallation? _value;

    /// <summary>
    /// Initializes the result.
    /// </summary>
    /// <param name="value">The installation, or <see langword="null"/> for a refusal.</param>
    /// <param name="failure">The refusal, or <see langword="null"/> for an installation.</param>
    private ContaboPrepared(ContaboInstallation? value, PanelRefusalReason? failure)
    {
        _value = value;
        Failure = failure;
    }

    /// <summary>
    /// Gets the refusal, or <see langword="null"/> when the installation is ready.
    /// </summary>
    public PanelRefusalReason? Failure { get; }

    /// <summary>
    /// Gets the refusal.
    /// </summary>
    /// <exception cref="InvalidOperationException">The installation is ready and there is no refusal.</exception>
    public PanelRefusalReason Refusal => Failure ?? throw new InvalidOperationException("A ready installation has no refusal.");

    /// <summary>
    /// Gets the installation.
    /// </summary>
    /// <exception cref="InvalidOperationException">The preparation was refused.</exception>
    public ContaboInstallation Value => _value ?? throw new InvalidOperationException("A refused installation has no value.");

    /// <summary>
    /// Builds a ready installation.
    /// </summary>
    /// <param name="installation">The installation.</param>
    /// <returns>The result.</returns>
    public static ContaboPrepared Ready(ContaboInstallation installation)
    {
        return new ContaboPrepared(installation, null);
    }

    /// <summary>
    /// Builds a refusal.
    /// </summary>
    /// <param name="reason">The reason for the host.</param>
    /// <returns>The result.</returns>
    public static ContaboPrepared Refuse(PanelRefusalReason reason)
    {
        return new ContaboPrepared(null, reason);
    }
}
