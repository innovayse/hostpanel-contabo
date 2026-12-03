namespace Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

/// <summary>
/// The status words of a Contabo instance, as the API documents them for <c>instanceStatus</c>. The values are fixed;
/// a word is read by its exact name in <see cref="ContaboInstanceStatuses"/>, never by position.
/// </summary>
public enum ContaboInstanceStatus
{
    /// <summary><c>provisioning</c>: the order is being set up.</summary>
    Provisioning = 1,

    /// <summary><c>uninstalled</c>: the instance holds no operating system.</summary>
    Uninstalled = 2,

    /// <summary><c>running</c>: the instance is powered on.</summary>
    Running = 3,

    /// <summary><c>stopped</c>: the instance is powered off.</summary>
    Stopped = 4,

    /// <summary><c>error</c>: the platform reports an error on the instance.</summary>
    Error = 5,

    /// <summary><c>installing</c>: an operating system is being installed.</summary>
    Installing = 6,

    /// <summary><c>unknown</c>: the platform does not know the state.</summary>
    Unknown = 7,

    /// <summary><c>manual_provisioning</c>: the order is set up by hand on the vendor's side.</summary>
    ManualProvisioning = 8,

    /// <summary><c>product_not_available</c>: the product cannot be provided at the moment.</summary>
    ProductNotAvailable = 9,

    /// <summary><c>verification_required</c>: the vendor holds the order until the customer is verified.</summary>
    VerificationRequired = 10,

    /// <summary><c>rescue</c>: the instance runs the rescue system.</summary>
    Rescue = 11,

    /// <summary><c>pending_payment</c>: the vendor holds the order until it is paid.</summary>
    PendingPayment = 12,

    /// <summary><c>other</c>: a state the vendor does not name.</summary>
    Other = 13,

    /// <summary><c>reset_password</c>: a root password reset is being applied.</summary>
    ResetPassword = 14,
}
