using Hostpanel.Sdk.Plugins.VirtualServers;

namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The products a Contabo instance can be ordered as. The API has no call that lists them: the product ids, names and
/// disk sizes below are the table in the description of <c>POST /v1/compute/instances</c> of the Contabo API
/// documentation. The Storage VPS products of that table are left out, because the same documentation states that Storage
/// VPS are not supported by the API. The documentation gives no processor or memory figures, so a plan carries none.
/// </summary>
public static class ContaboPlans
{
    /// <summary>
    /// Bytes in one gigabyte as the plan table counts disk sizes; read as a binary gigabyte, see the README.
    /// </summary>
    private const long BytesPerGigabyte = 1024L * 1024 * 1024;

    /// <summary>
    /// The product id and the disk size in gigabytes of every product the plugin offers, in the order of the table.
    /// </summary>
    private static readonly (string ProductId, int DiskGigabytes)[] Table =
    [
        ("V153", 100),
        ("V154", 200),
        ("V155", 300),
        ("V156", 400),
        ("V157", 500),
        ("V158", 600),
        ("V159", 150),
        ("V160", 300),
        ("V161", 450),
        ("V162", 600),
        ("V163", 750),
        ("V164", 900),
        ("V8", 180),
        ("V9", 240),
        ("V10", 360),
        ("V11", 480),
        ("V16", 720),
    ];

    /// <summary>
    /// Gets every plan once, named by its product id.
    /// </summary>
    public static IReadOnlyList<VirtualServerPlan> All { get; } =
        Table.Select(row => new VirtualServerPlan(row.ProductId, null, null, row.DiskGigabytes * BytesPerGigabyte))
            .ToArray();

    /// <summary>
    /// Tells whether a product id is one the plugin offers. The comparison is exact.
    /// </summary>
    /// <param name="productId">The product id the host sent.</param>
    /// <returns><see langword="true"/> for a listed product id.</returns>
    public static bool IsKnown(string? productId)
    {
        return productId is not null && Table.Any(row => string.Equals(row.ProductId, productId, StringComparison.Ordinal));
    }
}
