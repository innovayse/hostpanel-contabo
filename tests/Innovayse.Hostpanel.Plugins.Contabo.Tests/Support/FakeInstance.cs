namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

/// <summary>
/// One instance the fake Contabo holds, with the members the plugin reads and the facts the tests assert.
/// </summary>
internal sealed class FakeInstance
{
    /// <summary>
    /// Initializes the instance.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="displayName">The display name.</param>
    /// <param name="productId">The product id.</param>
    /// <param name="region">The region slug.</param>
    /// <param name="status">The status word.</param>
    public FakeInstance(long id, string displayName, string productId, string region, string status)
    {
        Id = id;
        DisplayName = displayName;
        ProductId = productId;
        Region = region;
        Status = status;
    }

    /// <summary>Gets the instance id.</summary>
    public long Id { get; }

    /// <summary>Gets or sets the display name.</summary>
    public string DisplayName { get; set; }

    /// <summary>Gets the product id.</summary>
    public string ProductId { get; }

    /// <summary>Gets the region slug.</summary>
    public string Region { get; }

    /// <summary>Gets or sets the status word.</summary>
    public string Status { get; set; }

    /// <summary>Gets or sets the image installed, or <see langword="null"/>.</summary>
    public string? ImageId { get; set; }

    /// <summary>Gets or sets the primary IPv4 address; synthetic, from the documentation range.</summary>
    public string Ipv4 { get; set; } = "192.0.2.10";

    /// <summary>Gets or sets the primary IPv6 address; synthetic, from the documentation range.</summary>
    public string Ipv6 { get; set; } = "2001:db8::10";

    /// <summary>Gets or sets the day the contract ends, as <c>yyyy-MM-dd</c>, or <see langword="null"/> when not cancelled.</summary>
    public string? CancelDate { get; set; }

    /// <summary>Gets or sets the id of the root password secret the last installation or reset used.</summary>
    public long? RootPasswordSecret { get; set; }

    /// <summary>Gets or sets the ids of the SSH key secrets the last installation used.</summary>
    public IReadOnlyList<long> SshKeySecrets { get; set; } = [];

    /// <summary>Gets or sets the administrative user of the last installation.</summary>
    public string? DefaultUser { get; set; }

    /// <summary>Gets or sets the contract period the order named, in months.</summary>
    public int Period { get; set; }

    /// <summary>Gets or sets how many reinstalls the instance had.</summary>
    public int Reinstalls { get; set; }

    /// <summary>Gets or sets how many restarts the instance had.</summary>
    public int Restarts { get; set; }

    /// <summary>Gets or sets how many root password resets the instance had.</summary>
    public int PasswordResets { get; set; }
}
