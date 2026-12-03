using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to the Contabo API for one account. Each answers the value, or a clear, final refusal as a
/// <see cref="ContaboFailure"/>; every answer that leaves the outcome unknown is thrown as a
/// <see cref="ContaboApiException"/>, so the host retries.
/// </summary>
public interface IContaboApi
{
    /// <summary>
    /// Reads an instance.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The instance, or a refusal (<see cref="ContaboFailure.NotFound"/> when the platform has no such instance).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<ContaboInstance>> GetInstanceAsync(long id, CancellationToken ct);

    /// <summary>
    /// Finds the instances whose display name is exactly the given one, reading every page.
    /// </summary>
    /// <param name="displayName">The display name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The instances, empty when there is none, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<IReadOnlyList<ContaboInstance>>> FindInstancesAsync(string displayName, CancellationToken ct);

    /// <summary>
    /// Reads one page of the instances of the account.
    /// </summary>
    /// <param name="page">The page number, starting at 1.</param>
    /// <param name="size">How many instances a page holds.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<ContaboPage<ContaboInstance>>> ListInstancesAsync(int page, int size, CancellationToken ct);

    /// <summary>
    /// Orders an instance. The platform takes it as a paid order with the contract period given.
    /// </summary>
    /// <param name="instance">The instance to order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The id of the new instance, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<ContaboId>> CreateInstanceAsync(ContaboNewInstance instance, CancellationToken ct);

    /// <summary>
    /// Reinstalls an instance, erasing its disk.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="installation">What to install.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a refusal (<see cref="ContaboFailure.NotFound"/> among them).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult> ReinstallAsync(long id, ContaboInstallation installation, CancellationToken ct);

    /// <summary>
    /// Sets the root password of an instance from a stored secret.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="passwordSecretId">The id of the secret that holds the password.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a refusal (<see cref="ContaboFailure.NotFound"/> among them).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult> ResetPasswordAsync(long id, long passwordSecretId, CancellationToken ct);

    /// <summary>
    /// Sends a power action.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="action">The action.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a refusal (<see cref="ContaboFailure.NotFound"/> among them).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult> PowerAsync(long id, ContaboPowerAction action, CancellationToken ct);

    /// <summary>
    /// Cancels the contract of an instance at the earliest date the platform allows. The instance is not deleted now: the
    /// platform keeps it, and bills it, until its <see cref="ContaboInstance.CancelDate"/>.
    /// </summary>
    /// <param name="id">The instance id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The day the contract ends, or a refusal (<see cref="ContaboFailure.NotFound"/> among them).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown, or the answer holds no date.</exception>
    Task<ContaboResult<ContaboCancellation>> CancelAsync(long id, CancellationToken ct);

    /// <summary>
    /// Reads an image.
    /// </summary>
    /// <param name="imageId">The image id, a well formed UUID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The image, or a refusal (<see cref="ContaboFailure.NotFound"/> for an unknown image).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<ContaboImage>> GetImageAsync(string imageId, CancellationToken ct);

    /// <summary>
    /// Lists every image the account can install, reading every page.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The images, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<IReadOnlyList<ContaboImage>>> ListImagesAsync(CancellationToken ct);

    /// <summary>
    /// Lists every data centre, reading every page.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The data centres, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<IReadOnlyList<ContaboDataCenter>>> ListDataCentersAsync(CancellationToken ct);

    /// <summary>
    /// Finds the stored secrets whose name is exactly the given one.
    /// </summary>
    /// <param name="name">The secret name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The ids of the secrets, empty when there is none, or a refusal.</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<IReadOnlyList<ContaboId>>> FindSecretsAsync(string name, CancellationToken ct);

    /// <summary>
    /// Stores a new secret.
    /// </summary>
    /// <param name="name">The secret name.</param>
    /// <param name="kind">The kind of secret.</param>
    /// <param name="value">The value; a secret that is never logged.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The id of the secret, or a refusal (<see cref="ContaboFailure.Rejected"/> for a value the policy refuses).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult<ContaboId>> CreateSecretAsync(string name, ContaboSecretKind kind, string value, CancellationToken ct);

    /// <summary>
    /// Replaces the value of a stored secret.
    /// </summary>
    /// <param name="id">The secret id.</param>
    /// <param name="value">The new value; a secret that is never logged.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a refusal (<see cref="ContaboFailure.Rejected"/> for a value the policy refuses).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult> UpdateSecretAsync(long id, string value, CancellationToken ct);

    /// <summary>
    /// Deletes a stored secret.
    /// </summary>
    /// <param name="id">The secret id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a refusal (<see cref="ContaboFailure.NotFound"/> for a secret that is gone).</returns>
    /// <exception cref="ContaboApiException">The outcome is unknown.</exception>
    Task<ContaboResult> DeleteSecretAsync(long id, CancellationToken ct);
}
