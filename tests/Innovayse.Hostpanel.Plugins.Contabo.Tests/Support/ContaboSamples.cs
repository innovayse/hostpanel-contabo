using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Support;

/// <summary>
/// The answer bodies of the fake, shaped after the schemas and examples of the Contabo API documentation
/// (<c>https://api.contabo.com/api-v1.yaml</c>): <c>FindInstanceResponse</c>, <c>ListInstancesResponse</c>,
/// <c>CreateInstanceResponse</c>, <c>ReinstallInstanceResponse</c>, <c>CancelInstanceResponse</c>, the action answers,
/// <c>ListImageResponse</c>, <c>FindImageResponse</c>, <c>ListDataCenterResponse</c>, <c>CreateSecretResponse</c> and
/// <c>ListSecretResponse</c>, and the standard OAuth2 token answer of the documented Keycloak endpoint. Every member the
/// documentation lists as required is present, including those the plugin does not read, so a plugin that relied on a
/// missing member would fail here. Values are synthetic: documentation address ranges and made up ids.
/// </summary>
internal static class ContaboSamples
{
    /// <summary>
    /// The OAuth2 error answer of the token endpoint for wrong credentials.
    /// </summary>
    public const string TokenError = "{\"error\":\"invalid_grant\",\"error_description\":\"Invalid user credentials\"}";

    /// <summary>
    /// Gets the images the fake lists.
    /// </summary>
    public static IReadOnlyList<FakeImage> Images { get; } =
    [
        new(FakeContabo.UbuntuImage, "ubuntu-22.04", "Linux"),
        new(FakeContabo.WindowsImage, "windows-server-2022-standard", "Windows"),
    ];

    /// <summary>
    /// Builds a token answer.
    /// </summary>
    /// <param name="token">The access token.</param>
    /// <param name="lifetimeSeconds">The stated lifetime.</param>
    /// <returns>The body.</returns>
    public static string TokenAnswer(string token, int lifetimeSeconds)
    {
        return JsonSerializer.Serialize(new
        {
            access_token = token,
            expires_in = lifetimeSeconds,
            refresh_expires_in = 600,
            refresh_token = "refresh-token-SAMPLE",
            token_type = "Bearer",
            scope = "profile email",
        });
    }

    /// <summary>
    /// Builds the answer of a read of one instance.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The body.</returns>
    public static string InstanceEnvelope(FakeInstance instance)
    {
        return JsonSerializer.Serialize(new
        {
            data = new[] { Instance(instance) },
            _links = new { self = "/v1/compute/instances/" + instance.Id },
        });
    }

    /// <summary>
    /// Builds a page of instances.
    /// </summary>
    /// <param name="all">Every matching instance.</param>
    /// <param name="page">The page wanted.</param>
    /// <param name="size">The page size.</param>
    /// <returns>The body.</returns>
    public static string InstanceList(IReadOnlyList<FakeInstance> all, int page, int size)
    {
        var pages = Math.Max(1, (all.Count + size - 1) / size);
        return JsonSerializer.Serialize(new
        {
            _pagination = new { size, totalElements = all.Count, totalPages = pages, page },
            data = all.Skip((page - 1) * size).Take(size).Select(Instance).ToArray(),
            _links = Links("/v1/compute/instances", page, pages),
        });
    }

    /// <summary>
    /// Builds the answer of an order.
    /// </summary>
    /// <param name="instance">The new instance.</param>
    /// <returns>The body.</returns>
    public static string CreatedAnswer(FakeInstance instance)
    {
        return JsonSerializer.Serialize(new
        {
            data = new[]
            {
                new
                {
                    tenantId = "DE",
                    customerId = "54321",
                    instanceId = instance.Id,
                    createdDate = "2026-12-02T09:30:00.000Z",
                    imageId = instance.ImageId,
                    productId = instance.ProductId,
                    region = instance.Region,
                    addOns = Array.Empty<object>(),
                    osType = "Linux",
                    status = instance.Status,
                    sshKeys = instance.SshKeySecrets,
                },
            },
            _links = new { self = "/v1/compute/instances/" + instance.Id },
        });
    }

    /// <summary>
    /// Builds the answer of a power action or a password reset.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="action">The action word.</param>
    /// <returns>The body.</returns>
    public static string ActionAnswer(long id, string action)
    {
        return JsonSerializer.Serialize(new
        {
            data = new[] { new { tenantId = "DE", customerId = "54321", instanceId = id, action } },
            _links = new { self = "/v1/compute/instances/" + id + "/actions/" + action },
        });
    }

    /// <summary>
    /// Builds the answer of a reinstall.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <returns>The body.</returns>
    public static string ReinstallAnswer(long id)
    {
        return JsonSerializer.Serialize(new
        {
            data = new[] { new { tenantId = "DE", customerId = "54321", instanceId = id, createdDate = "2026-12-02T09:30:00.000Z" } },
            _links = new { self = "/v1/compute/instances/" + id },
        });
    }

    /// <summary>
    /// Builds the answer of a cancellation.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="cancelDate">The day the contract ends.</param>
    /// <returns>The body.</returns>
    public static string CancelAnswer(long id, string cancelDate)
    {
        return JsonSerializer.Serialize(new
        {
            data = new[] { new { tenantId = "DE", customerId = "54321", instanceId = id, cancelDate } },
            _links = new { self = "/v1/compute/instances/" + id + "/cancel" },
        });
    }

    /// <summary>
    /// Builds a page of images.
    /// </summary>
    /// <param name="page">The page wanted.</param>
    /// <param name="size">The page size.</param>
    /// <returns>The body.</returns>
    public static string ImageList(int page, int size)
    {
        var pages = Math.Max(1, (Images.Count + size - 1) / size);
        return JsonSerializer.Serialize(new
        {
            _pagination = new { size, totalElements = Images.Count, totalPages = pages, page },
            data = Images.Skip((page - 1) * size).Take(size).Select(Image).ToArray(),
            _links = Links("/v1/compute/images", page, pages),
        });
    }

    /// <summary>
    /// Builds the answer of a read of one image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <returns>The body.</returns>
    public static string ImageEnvelope(FakeImage image)
    {
        return JsonSerializer.Serialize(new
        {
            data = new[] { Image(image) },
            _links = new { self = "/v1/compute/images/" + image.Id },
        });
    }

    /// <summary>
    /// Builds the data centre listing: two in the EU, one that hosts object storage only, and one in a region a create
    /// does not accept.
    /// </summary>
    /// <returns>The body.</returns>
    public static string DataCenterList()
    {
        var centres = new[]
        {
            DataCenter("European Union 1", "EU1", ["VPS", "VDS", "Object-Storage"], "European Union", "EU"),
            DataCenter("European Union 2", "EU2", ["VPS"], "European Union", "EU"),
            DataCenter("United States East 1", "USE1", ["Object-Storage"], "United States (East)", "US-east"),
            DataCenter("Singapore 1", "SIN1", ["VPS", "VDS"], "Asia (Singapore)", "SIN"),
            DataCenter("Elsewhere 1", "XX1", ["VPS"], "Elsewhere", "XX"),
        };
        return JsonSerializer.Serialize(new
        {
            _pagination = new { size = 10, totalElements = centres.Length, totalPages = 1, page = 1 },
            data = centres,
            _links = Links("/v1/data-centers", 1, 1),
        });
    }

    /// <summary>
    /// Builds the answer of a create, a read or an update of one secret.
    /// </summary>
    /// <param name="secret">The secret.</param>
    /// <returns>The body.</returns>
    public static string SecretEnvelope(FakeSecret secret)
    {
        return JsonSerializer.Serialize(new
        {
            data = new[] { Secret(secret) },
            _links = new { self = "/v1/secrets/" + secret.Id },
        });
    }

    /// <summary>
    /// Builds a page of secrets. A listing carries no value, as the documentation says.
    /// </summary>
    /// <param name="secrets">The secrets.</param>
    /// <returns>The body.</returns>
    public static string SecretList(IReadOnlyList<FakeSecret> secrets)
    {
        return JsonSerializer.Serialize(new
        {
            _pagination = new { size = 100, totalElements = secrets.Count, totalPages = 1, page = 1 },
            data = secrets.Select(s => new
            {
                tenantId = "DE",
                customerId = "54321",
                secretId = s.Id,
                name = s.Name,
                type = s.Type,
                createdAt = "2026-12-01T08:00:00.000Z",
                updatedAt = "2026-12-01T08:00:00.000Z",
            }).ToArray(),
            _links = Links("/v1/secrets", 1, 1),
        });
    }

    /// <summary>
    /// Describes one instance with every member <c>InstanceResponse</c> lists.
    /// </summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The object to serialize.</returns>
    private static object Instance(FakeInstance instance)
    {
        return new
        {
            tenantId = "DE",
            customerId = "54321",
            additionalIps = Array.Empty<object>(),
            name = "vmd" + instance.Id,
            displayName = instance.DisplayName,
            instanceId = instance.Id,
            dataCenter = "European Union 1",
            region = instance.Region,
            regionName = "European Union",
            productId = instance.ProductId,
            imageId = instance.ImageId,
            ipConfig = new
            {
                v4 = new { ip = instance.Ipv4, gateway = "192.0.2.1", netmaskCidr = 24, broadcast = "192.0.2.255", net = "192.0.2.0/24" },
                v6 = new { ip = instance.Ipv6, netmaskCidr = 64, gateway = "fe80::1" },
            },
            macAddress = "F2:65:50:F3:63:A1",
            ramMb = 8192,
            cpuCores = 4,
            osType = "Linux",
            diskMb = 102400,
            sshKeys = instance.SshKeySecrets,
            createdDate = "2026-12-01T08:00:00.000Z",
            cancelDate = instance.CancelDate ?? string.Empty,
            status = instance.Status,
            vHostId = 73395,
            vHostNumber = 1001,
            vHostName = "m1000",
            addOns = Array.Empty<object>(),
            errorMessage = string.Empty,
            productType = "ssd",
            productName = "Cloud VPS 4",
            defaultUser = instance.DefaultUser ?? "root",
        };
    }

    /// <summary>
    /// Describes one image with every member <c>ImageResponse</c> lists.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <returns>The object to serialize.</returns>
    private static object Image(FakeImage image)
    {
        return new
        {
            imageId = image.Id,
            tenantId = "DE",
            customerId = "54321",
            name = image.Name,
            description = image.Name,
            url = string.Empty,
            sizeMb = 1024,
            uploadedSizeMb = 1024,
            osType = image.OsType,
            version = "1",
            format = "qcow2",
            status = "downloaded",
            errorMessage = string.Empty,
            standardImage = true,
            gpu = false,
            creationDate = "2026-01-01T00:00:00.000Z",
            lastModifiedDate = "2026-01-01T00:00:00.000Z",
            tags = Array.Empty<object>(),
        };
    }

    /// <summary>
    /// Describes one data centre with every member <c>DataCenterResponse</c> lists.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="slug">The slug.</param>
    /// <param name="capabilities">The capabilities.</param>
    /// <param name="regionName">The region name.</param>
    /// <param name="regionSlug">The region slug.</param>
    /// <returns>The object to serialize.</returns>
    private static object DataCenter(string name, string slug, string[] capabilities, string regionName, string regionSlug)
    {
        return new
        {
            name,
            slug,
            capabilities,
            s3Url = "s3.example.test",
            regionName,
            regionSlug,
            tenantId = "DE",
            customerId = "54321",
        };
    }

    /// <summary>
    /// Describes one secret as an answer of a create; the value is left out, as the plugin never needs it.
    /// </summary>
    /// <param name="secret">The secret.</param>
    /// <returns>The object to serialize.</returns>
    private static object Secret(FakeSecret secret)
    {
        return new
        {
            tenantId = "DE",
            customerId = "54321",
            secretId = secret.Id,
            name = secret.Name,
            type = secret.Type,
            createdAt = "2026-12-01T08:00:00.000Z",
            updatedAt = "2026-12-01T08:00:00.000Z",
        };
    }

    /// <summary>
    /// Builds the <c>_links</c> of a listing.
    /// </summary>
    /// <param name="path">The path of the listing.</param>
    /// <param name="page">The page.</param>
    /// <param name="pages">The number of pages.</param>
    /// <returns>The object to serialize.</returns>
    private static object Links(string path, int page, int pages)
    {
        return new
        {
            first = path + "?page=1",
            previous = path + "?page=" + Math.Max(1, page - 1),
            self = path + "?page=" + page,
            next = path + "?page=" + Math.Min(pages, page + 1),
            last = path + "?page=" + pages,
        };
    }
}
