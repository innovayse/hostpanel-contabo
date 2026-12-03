namespace Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

/// <summary>
/// The kinds of secret the Contabo secrets store keeps, as the API documents them for <c>type</c>. The values are fixed.
/// </summary>
public enum ContaboSecretKind
{
    /// <summary><c>password</c>: a root or administrator password.</summary>
    Password = 1,

    /// <summary><c>ssh</c>: a public SSH key.</summary>
    Ssh = 2,
}
