namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;

/// <summary>
/// The labels of the calls, used in log lines and exception messages instead of an address, so neither ever holds an id,
/// a name or a credential.
/// </summary>
internal static class ContaboOperations
{
    /// <summary>The token request.</summary>
    public const string Token = "get access token";

    /// <summary>The read of one instance.</summary>
    public const string GetInstance = "get instance";

    /// <summary>The instance listing.</summary>
    public const string ListInstances = "list instances";

    /// <summary>The order of an instance.</summary>
    public const string CreateInstance = "create instance";

    /// <summary>The reinstall of an instance.</summary>
    public const string Reinstall = "reinstall instance";

    /// <summary>The root password reset.</summary>
    public const string ResetPassword = "reset password";

    /// <summary>A power action.</summary>
    public const string Power = "power action";

    /// <summary>The cancellation of a contract.</summary>
    public const string Cancel = "cancel instance";

    /// <summary>The read of one image.</summary>
    public const string GetImage = "get image";

    /// <summary>The image listing.</summary>
    public const string ListImages = "list images";

    /// <summary>The data centre listing.</summary>
    public const string ListDataCenters = "list data centers";

    /// <summary>The secret listing.</summary>
    public const string ListSecrets = "list secrets";

    /// <summary>The creation of a secret.</summary>
    public const string CreateSecret = "create secret";

    /// <summary>The update of a secret.</summary>
    public const string UpdateSecret = "update secret";

    /// <summary>The deletion of a secret.</summary>
    public const string DeleteSecret = "delete secret";
}
