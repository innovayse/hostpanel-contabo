using System.Globalization;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure;

/// <summary>
/// Maps the platform's JSON shapes to the Domain types, so no Wire record leaves Infrastructure. An answer that lacks a
/// member the plugin cannot do without is thrown as <see cref="ContaboApiFailureKind.Unexpected"/>.
/// </summary>
internal static class ContaboWireMapper
{
    /// <summary>
    /// The format of a cancellation date.
    /// </summary>
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// The capability a data centre lists when it hosts virtual private servers.
    /// </summary>
    private const string VpsCapability = "VPS";

    /// <summary>
    /// The capability a data centre lists when it hosts virtual dedicated servers.
    /// </summary>
    private const string VdsCapability = "VDS";

    /// <summary>
    /// Maps an instance.
    /// </summary>
    /// <param name="operation">The label of the call that read it.</param>
    /// <param name="wire">The instance as the platform wrote it.</param>
    /// <returns>The instance.</returns>
    /// <exception cref="ContaboApiException">The instance has no valid id.</exception>
    public static ContaboInstance Instance(string operation, ContaboInstanceWire wire)
    {
        if (wire.InstanceId <= 0)
        {
            throw new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, "an instance has no valid id");
        }

        return new ContaboInstance(
            wire.InstanceId,
            wire.DisplayName ?? string.Empty,
            ContaboInstanceStatuses.Parse(wire.Status),
            wire.ProductId ?? string.Empty,
            wire.Region ?? string.Empty,
            Address(wire.IpConfig?.V4),
            Address(wire.IpConfig?.V6),
            wire.CpuCores,
            ContaboSizes.FromMegabytes(wire.RamMb),
            ContaboSizes.FromMegabytes(wire.DiskMb),
            Date(wire.CancelDate));
    }

    /// <summary>
    /// Maps the one instance of a read.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The instance.</returns>
    /// <exception cref="ContaboApiException">The answer does not hold exactly one instance.</exception>
    public static ContaboInstance SingleInstance(string operation, ContaboInstancesWire wire)
    {
        return Instance(operation, Single(operation, wire.Data));
    }

    /// <summary>
    /// Maps a page of instances.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ContaboApiException">The answer has no paging figures or no data.</exception>
    public static ContaboPage<ContaboInstance> InstancePage(string operation, ContaboInstancesWire wire)
    {
        var items = Data(operation, wire.Data).Select(item => Instance(operation, item)).ToArray();
        return Page(operation, wire.Pagination, items);
    }

    /// <summary>
    /// Maps an image.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The image as the platform wrote it.</param>
    /// <returns>The image.</returns>
    /// <exception cref="ContaboApiException">The image has no well formed id.</exception>
    public static ContaboImage Image(string operation, ContaboImageWire wire)
    {
        if (!ContaboImageIds.IsWellFormed(wire.ImageId) || wire.ImageId is null)
        {
            throw new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, "an image has no valid id");
        }

        return new ContaboImage(wire.ImageId, wire.Name ?? string.Empty, wire.OsType ?? string.Empty);
    }

    /// <summary>
    /// Maps the one image of a read.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The image.</returns>
    /// <exception cref="ContaboApiException">The answer does not hold exactly one valid image.</exception>
    public static ContaboImage SingleImage(string operation, ContaboImagesWire wire)
    {
        return Image(operation, Single(operation, wire.Data));
    }

    /// <summary>
    /// Maps a page of images.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ContaboApiException">The answer has no paging figures, no data or an image without a valid id.</exception>
    public static ContaboPage<ContaboImage> ImagePage(string operation, ContaboImagesWire wire)
    {
        var items = Data(operation, wire.Data).Select(item => Image(operation, item)).ToArray();
        return Page(operation, wire.Pagination, items);
    }

    /// <summary>
    /// Maps a page of data centres. A data centre without a region slug is left out: it cannot be offered.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ContaboApiException">The answer has no paging figures or no data.</exception>
    public static ContaboPage<ContaboDataCenter> DataCenterPage(string operation, ContaboDataCentersWire wire)
    {
        var items = Data(operation, wire.Data)
            .Where(item => !string.IsNullOrEmpty(item.RegionSlug))
            .Select(item => new ContaboDataCenter(
                item.RegionSlug ?? string.Empty,
                item.RegionName ?? string.Empty,
                item.Capabilities is { } capabilities
                    && (capabilities.Contains(VpsCapability, StringComparer.Ordinal)
                        || capabilities.Contains(VdsCapability, StringComparer.Ordinal))))
            .ToArray();
        return Page(operation, wire.Pagination, items);
    }

    /// <summary>
    /// Maps a page of secrets to the ids of those whose name is exactly the one looked for; the name filter of the API is
    /// not documented as exact.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <param name="name">The name looked for.</param>
    /// <returns>The page of ids.</returns>
    /// <exception cref="ContaboApiException">The answer has no paging figures or no data.</exception>
    public static ContaboPage<ContaboId> SecretPage(string operation, ContaboSecretsWire wire, string name)
    {
        var items = Data(operation, wire.Data)
            .Where(item => item.SecretId > 0 && string.Equals(item.Name, name, StringComparison.Ordinal))
            .Select(item => new ContaboId(item.SecretId))
            .ToArray();
        return Page(operation, wire.Pagination, items);
    }

    /// <summary>
    /// Maps the id of the secret a create answered.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The id.</returns>
    /// <exception cref="ContaboApiException">The answer does not hold exactly one secret with a valid id.</exception>
    public static ContaboId CreatedSecret(string operation, ContaboSecretsWire wire)
    {
        var secret = Single(operation, wire.Data);
        if (secret.SecretId <= 0)
        {
            throw new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, "the secret has no valid id");
        }

        return new ContaboId(secret.SecretId);
    }

    /// <summary>
    /// Maps the id of the instance an order answered.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The id.</returns>
    /// <exception cref="ContaboApiException">The answer does not hold exactly one instance with a valid id.</exception>
    public static ContaboId CreatedInstance(string operation, ContaboCreatedEnvelopeWire wire)
    {
        var created = Single(operation, wire.Data);
        if (created.InstanceId <= 0)
        {
            throw new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, "the instance has no valid id");
        }

        return new ContaboId(created.InstanceId);
    }

    /// <summary>
    /// Maps the answer of a cancellation.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The day the contract ends.</returns>
    /// <exception cref="ContaboApiException">The answer does not hold exactly one entry with a valid date.</exception>
    public static ContaboCancellation Cancellation(string operation, ContaboCancelEnvelopeWire wire)
    {
        var cancelled = Single(operation, wire.Data);
        return Date(cancelled.CancelDate) is { } date
            ? new ContaboCancellation(date)
            : throw new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, "the cancellation has no valid date");
    }

    /// <summary>
    /// Writes the kind of a secret as the API names it.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The word.</returns>
    /// <exception cref="InvalidOperationException">The kind is a value this code does not handle.</exception>
    public static string SecretType(ContaboSecretKind kind)
    {
        return kind switch
        {
            ContaboSecretKind.Password => "password",
            ContaboSecretKind.Ssh => "ssh",
            _ => throw new InvalidOperationException("The secret kind is a value this code does not handle."),
        };
    }

    /// <summary>
    /// Reads an address, treating an empty one as none.
    /// </summary>
    /// <param name="wire">The address entry, or <see langword="null"/>.</param>
    /// <returns>The address, or <see langword="null"/>.</returns>
    private static string? Address(ContaboIpWire? wire)
    {
        return wire?.Ip is { } ip && !string.IsNullOrWhiteSpace(ip) ? ip : null;
    }

    /// <summary>
    /// Reads a cancellation date.
    /// </summary>
    /// <param name="text">The date as written, or <see langword="null"/> or empty for none.</param>
    /// <returns>The date, or <see langword="null"/> when there is none or it is not a date.</returns>
    private static DateOnly? Date(string? text)
    {
        return DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    /// <summary>
    /// Takes the data of a listing.
    /// </summary>
    /// <typeparam name="T">The kind of item.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="data">The <c>data</c> member.</param>
    /// <returns>The items.</returns>
    /// <exception cref="ContaboApiException">The answer has no data member.</exception>
    private static IReadOnlyList<T> Data<T>(string operation, IReadOnlyList<T>? data)
    {
        return data ?? throw new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, "the answer has no data");
    }

    /// <summary>
    /// Takes the one item of an answer whose data is an array of one.
    /// </summary>
    /// <typeparam name="T">The kind of item.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="data">The <c>data</c> member.</param>
    /// <returns>The item.</returns>
    /// <exception cref="ContaboApiException">The data does not hold exactly one item.</exception>
    private static T Single<T>(string operation, IReadOnlyList<T>? data)
        where T : class
    {
        var items = Data(operation, data);
        return items.Count == 1
            ? items[0]
            : throw new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, "the answer does not hold one item");
    }

    /// <summary>
    /// Builds a page from the paging figures.
    /// </summary>
    /// <typeparam name="T">The kind of item.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="pagination">The paging figures.</param>
    /// <param name="items">The items.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ContaboApiException">The paging figures are missing or not whole, non negative numbers.</exception>
    private static ContaboPage<T> Page<T>(string operation, ContaboPaginationWire? pagination, IReadOnlyList<T> items)
    {
        if (Whole(pagination?.Page) is not { } page
            || Whole(pagination?.TotalPages) is not { } pages
            || Whole(pagination?.TotalElements) is not { } total)
        {
            throw new ContaboApiException(ContaboApiFailureKind.Unexpected, operation, "the answer has no paging figures");
        }

        return new ContaboPage<T>(items, page, pages, total);
    }

    /// <summary>
    /// Reads a figure that must be a whole, non negative number.
    /// </summary>
    /// <param name="value">The figure, or <see langword="null"/>.</param>
    /// <returns>The figure, or <see langword="null"/> when it is missing or not a whole number in range.</returns>
    private static int? Whole(double? value)
    {
        return value is { } number && number >= 0 && number <= int.MaxValue && Math.Floor(number) == number
            ? (int)number
            : null;
    }
}
