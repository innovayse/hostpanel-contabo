using System.Globalization;
using Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure;

/// <summary>
/// The Contabo API of one account, over the client the host's transport provides. Every call goes through
/// <see cref="ContaboSender"/>, which signs it, bounds it and classifies its answer.
/// </summary>
internal sealed class ContaboApiClient : IContaboApi
{
    /// <summary>
    /// Sends the calls and reads their answers.
    /// </summary>
    private readonly ContaboSender _sender;

    /// <summary>
    /// How many pages of a listing are read at most.
    /// </summary>
    private readonly int _maxPages;

    /// <summary>
    /// Initializes the client.
    /// </summary>
    /// <param name="http">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the platform answers and the credentials.</param>
    /// <param name="time">The clock the deadlines and the token lifetimes are measured on.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    /// <param name="tokens">The tokens of the accounts, shared by every call of the provider.</param>
    public ContaboApiClient(
        HttpClient http,
        ContaboEndpoint endpoint,
        TimeProvider time,
        ILogger logger,
        ContaboLimits limits,
        ContaboTokenCache tokens)
    {
        _sender = new ContaboSender(http, endpoint, logger, limits, time, tokens);
        _maxPages = limits.MaxPages;
    }

    /// <inheritdoc/>
    public async Task<ContaboResult<ContaboInstance>> GetInstanceAsync(long id, CancellationToken ct)
    {
        const string operation = ContaboOperations.GetInstance;
        var read = await _sender.SendAsync<ContaboInstancesWire>(
            ContaboCall.Get(operation, ContaboPaths.Instance(id), []),
            ct);
        return read.Failure is { } failure
            ? ContaboResult<ContaboInstance>.Fail(failure)
            : ContaboResult<ContaboInstance>.Accept(ContaboWireMapper.SingleInstance(operation, read.Value));
    }

    /// <inheritdoc/>
    public async Task<ContaboResult<IReadOnlyList<ContaboInstance>>> FindInstancesAsync(
        string displayName,
        CancellationToken ct)
    {
        var all = await ReadAllAsync(
            page => InstancesPageAsync(page, ContaboQuery.ListingPageSize, displayName, ct),
            ct);
        if (all.Failure is { } failure)
        {
            return ContaboResult<IReadOnlyList<ContaboInstance>>.Fail(failure);
        }

        // The display name filter is not documented as exact, so only exact names count.
        IReadOnlyList<ContaboInstance> exact = all.Value
            .Where(instance => string.Equals(instance.DisplayName, displayName, StringComparison.Ordinal))
            .ToArray();
        return ContaboResult<IReadOnlyList<ContaboInstance>>.Accept(exact);
    }

    /// <inheritdoc/>
    public Task<ContaboResult<ContaboPage<ContaboInstance>>> ListInstancesAsync(int page, int size, CancellationToken ct)
    {
        return InstancesPageAsync(page, size, null, ct);
    }

    /// <inheritdoc/>
    public async Task<ContaboResult<ContaboId>> CreateInstanceAsync(ContaboNewInstance instance, CancellationToken ct)
    {
        const string operation = ContaboOperations.CreateInstance;
        var installation = instance.Installation;
        var body = new ContaboCreateInstanceWire(
            installation.ImageId,
            instance.ProductId,
            instance.Region,
            Keys(installation),
            installation.RootPasswordSecretId,
            instance.PeriodMonths,
            instance.DisplayName,
            installation.DefaultUser);
        var created = await _sender.SendAsync<ContaboCreatedEnvelopeWire>(
            ContaboCall.Post(operation, ContaboPaths.Instances, body),
            ct);
        return created.Failure is { } failure
            ? ContaboResult<ContaboId>.Fail(failure)
            : ContaboResult<ContaboId>.Accept(ContaboWireMapper.CreatedInstance(operation, created.Value));
    }

    /// <inheritdoc/>
    public Task<ContaboResult> ReinstallAsync(long id, ContaboInstallation installation, CancellationToken ct)
    {
        var body = new ContaboReinstallWire(
            installation.ImageId,
            Keys(installation),
            installation.RootPasswordSecretId,
            installation.DefaultUser);
        return _sender.SendAsync(ContaboCall.Put(ContaboOperations.Reinstall, ContaboPaths.Instance(id), body), ct);
    }

    /// <inheritdoc/>
    public Task<ContaboResult> ResetPasswordAsync(long id, long passwordSecretId, CancellationToken ct)
    {
        return _sender.SendAsync(
            ContaboCall.Post(
                ContaboOperations.ResetPassword,
                ContaboPaths.Action(id, ContaboPaths.ResetPasswordAction),
                new ContaboResetPasswordWire(passwordSecretId)),
            ct);
    }

    /// <inheritdoc/>
    public Task<ContaboResult> PowerAsync(long id, ContaboPowerAction action, CancellationToken ct)
    {
        var word = action switch
        {
            ContaboPowerAction.Start => ContaboPaths.StartAction,
            ContaboPowerAction.Stop => ContaboPaths.StopAction,
            ContaboPowerAction.Restart => ContaboPaths.RestartAction,
            _ => throw new InvalidOperationException("The power action is a value this code does not handle."),
        };
        return _sender.SendAsync(ContaboCall.Post(ContaboOperations.Power, ContaboPaths.Action(id, word)), ct);
    }

    /// <inheritdoc/>
    public async Task<ContaboResult<ContaboCancellation>> CancelAsync(long id, CancellationToken ct)
    {
        const string operation = ContaboOperations.Cancel;
        var cancelled = await _sender.SendAsync<ContaboCancelEnvelopeWire>(
            ContaboCall.Post(operation, ContaboPaths.Cancel(id), new ContaboCancelWire()),
            ct);
        return cancelled.Failure is { } failure
            ? ContaboResult<ContaboCancellation>.Fail(failure)
            : ContaboResult<ContaboCancellation>.Accept(ContaboWireMapper.Cancellation(operation, cancelled.Value));
    }

    /// <inheritdoc/>
    public async Task<ContaboResult<ContaboImage>> GetImageAsync(string imageId, CancellationToken ct)
    {
        const string operation = ContaboOperations.GetImage;
        if (!ContaboImageIds.IsWellFormed(imageId))
        {
            return ContaboResult<ContaboImage>.Fail(ContaboFailure.NotFound);
        }

        var read = await _sender.SendAsync<ContaboImagesWire>(
            ContaboCall.Get(operation, ContaboPaths.Image(imageId), []),
            ct);
        return read.Failure is { } failure
            ? ContaboResult<ContaboImage>.Fail(failure)
            : ContaboResult<ContaboImage>.Accept(ContaboWireMapper.SingleImage(operation, read.Value));
    }

    /// <inheritdoc/>
    public Task<ContaboResult<IReadOnlyList<ContaboImage>>> ListImagesAsync(CancellationToken ct)
    {
        return ReadAllAsync(
            async page =>
            {
                const string operation = ContaboOperations.ListImages;
                var read = await _sender.SendAsync<ContaboImagesWire>(
                    ContaboCall.Get(operation, ContaboPaths.Images, Paging(page, ContaboQuery.ListingPageSize)),
                    ct);
                return read.Failure is { } failure
                    ? ContaboResult<ContaboPage<ContaboImage>>.Fail(failure)
                    : ContaboResult<ContaboPage<ContaboImage>>.Accept(ContaboWireMapper.ImagePage(operation, read.Value));
            },
            ct);
    }

    /// <inheritdoc/>
    public Task<ContaboResult<IReadOnlyList<ContaboDataCenter>>> ListDataCentersAsync(CancellationToken ct)
    {
        return ReadAllAsync(
            async page =>
            {
                const string operation = ContaboOperations.ListDataCenters;
                var read = await _sender.SendAsync<ContaboDataCentersWire>(
                    ContaboCall.Get(operation, ContaboPaths.DataCenters, Paging(page, ContaboQuery.ListingPageSize)),
                    ct);
                return read.Failure is { } failure
                    ? ContaboResult<ContaboPage<ContaboDataCenter>>.Fail(failure)
                    : ContaboResult<ContaboPage<ContaboDataCenter>>.Accept(
                        ContaboWireMapper.DataCenterPage(operation, read.Value));
            },
            ct);
    }

    /// <inheritdoc/>
    public Task<ContaboResult<IReadOnlyList<ContaboId>>> FindSecretsAsync(string name, CancellationToken ct)
    {
        return ReadAllAsync(
            async page =>
            {
                const string operation = ContaboOperations.ListSecrets;
                var query = new List<KeyValuePair<string, string>>(Paging(page, ContaboQuery.ListingPageSize))
                {
                    new(ContaboQuery.Name, name),
                };
                var read = await _sender.SendAsync<ContaboSecretsWire>(
                    ContaboCall.Get(operation, ContaboPaths.Secrets, query),
                    ct);
                return read.Failure is { } failure
                    ? ContaboResult<ContaboPage<ContaboId>>.Fail(failure)
                    : ContaboResult<ContaboPage<ContaboId>>.Accept(ContaboWireMapper.SecretPage(operation, read.Value, name));
            },
            ct);
    }

    /// <inheritdoc/>
    public async Task<ContaboResult<ContaboId>> CreateSecretAsync(
        string name,
        ContaboSecretKind kind,
        string value,
        CancellationToken ct)
    {
        const string operation = ContaboOperations.CreateSecret;
        var body = new ContaboCreateSecretWire(name, value, ContaboWireMapper.SecretType(kind));
        var created = await _sender.SendAsync<ContaboSecretsWire>(
            ContaboCall.Post(operation, ContaboPaths.Secrets, body),
            ct);
        return created.Failure is { } failure
            ? ContaboResult<ContaboId>.Fail(failure)
            : ContaboResult<ContaboId>.Accept(ContaboWireMapper.CreatedSecret(operation, created.Value));
    }

    /// <inheritdoc/>
    public Task<ContaboResult> UpdateSecretAsync(long id, string value, CancellationToken ct)
    {
        return _sender.SendAsync(
            ContaboCall.Patch(ContaboOperations.UpdateSecret, ContaboPaths.Secret(id), new ContaboUpdateSecretWire(value)),
            ct);
    }

    /// <inheritdoc/>
    public Task<ContaboResult> DeleteSecretAsync(long id, CancellationToken ct)
    {
        return _sender.SendAsync(ContaboCall.Delete(ContaboOperations.DeleteSecret, ContaboPaths.Secret(id)), ct);
    }

    /// <summary>
    /// Builds the paging arguments of a listing.
    /// </summary>
    /// <param name="page">The page number.</param>
    /// <param name="size">The page size.</param>
    /// <returns>The arguments.</returns>
    private static IReadOnlyList<KeyValuePair<string, string>> Paging(int page, int size)
    {
        return
        [
            new(ContaboQuery.Page, page.ToString(CultureInfo.InvariantCulture)),
            new(ContaboQuery.Size, size.ToString(CultureInfo.InvariantCulture)),
        ];
    }

    /// <summary>
    /// Builds the SSH key list of an installation.
    /// </summary>
    /// <param name="installation">The installation.</param>
    /// <returns>The key secret ids, or <see langword="null"/> when there is no key.</returns>
    private static IReadOnlyList<long>? Keys(ContaboInstallation installation)
    {
        return installation.SshKeySecretId is { } key ? [key] : null;
    }

    /// <summary>
    /// Reads one page of instances, filtered by display name when one is given.
    /// </summary>
    /// <param name="page">The page number.</param>
    /// <param name="size">The page size.</param>
    /// <param name="displayName">The display name filter, or <see langword="null"/> for none.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    private async Task<ContaboResult<ContaboPage<ContaboInstance>>> InstancesPageAsync(
        int page,
        int size,
        string? displayName,
        CancellationToken ct)
    {
        const string operation = ContaboOperations.ListInstances;
        var query = new List<KeyValuePair<string, string>>(Paging(page, size));
        if (displayName is not null)
        {
            query.Add(new(ContaboQuery.DisplayName, displayName));
        }

        var read = await _sender.SendAsync<ContaboInstancesWire>(
            ContaboCall.Get(operation, ContaboPaths.Instances, query),
            ct);
        return read.Failure is { } failure
            ? ContaboResult<ContaboPage<ContaboInstance>>.Fail(failure)
            : ContaboResult<ContaboPage<ContaboInstance>>.Accept(ContaboWireMapper.InstancePage(operation, read.Value));
    }

    /// <summary>
    /// Reads every page of a listing, up to the page limit.
    /// </summary>
    /// <typeparam name="T">The kind of item.</typeparam>
    /// <param name="readPage">Reads one page by its number.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every item of every page, or the first refusal.</returns>
    /// <exception cref="ContaboApiException">A read left the outcome unknown, or the listing did not end within the page limit.</exception>
    private async Task<ContaboResult<IReadOnlyList<T>>> ReadAllAsync<T>(
        Func<int, Task<ContaboResult<ContaboPage<T>>>> readPage,
        CancellationToken ct)
    {
        var items = new List<T>();
        for (var page = 1; page <= _maxPages; page++)
        {
            ct.ThrowIfCancellationRequested();
            var read = await readPage(page);
            if (read.Failure is { } failure)
            {
                return ContaboResult<IReadOnlyList<T>>.Fail(failure);
            }

            items.AddRange(read.Value.Items);
            if (!read.Value.HasNext)
            {
                return ContaboResult<IReadOnlyList<T>>.Accept(items);
            }
        }

        throw new ContaboApiException(ContaboApiFailureKind.Unexpected, "a listing did not end within the page limit");
    }
}
