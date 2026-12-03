namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

/// <summary>
/// One secret the fake Contabo secrets store holds.
/// </summary>
internal sealed class FakeSecret
{
    /// <summary>
    /// Initializes the secret.
    /// </summary>
    /// <param name="id">The secret id.</param>
    /// <param name="name">The secret name.</param>
    /// <param name="type">The kind, <c>password</c> or <c>ssh</c>.</param>
    /// <param name="value">The value.</param>
    public FakeSecret(long id, string name, string type, string value)
    {
        Id = id;
        Name = name;
        Type = type;
        Value = value;
    }

    /// <summary>Gets the secret id.</summary>
    public long Id { get; }

    /// <summary>Gets the secret name.</summary>
    public string Name { get; }

    /// <summary>Gets the kind.</summary>
    public string Type { get; }

    /// <summary>Gets or sets the value.</summary>
    public string Value { get; set; }
}
