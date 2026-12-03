using Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Contabo.Application;

/// <summary>
/// Writes and removes the secrets of a service in the Contabo secrets store. Contabo takes a root password and an SSH key
/// only as the id of a stored secret, so a create, a rebuild and a reset first store the value under the service's
/// secret name (<see cref="ContaboSecretNames"/>) and then pass its id. A secret that exists under the name is written
/// again rather than added twice, so a retry never piles up copies.
/// </summary>
internal sealed class ContaboSecretStore
{
    /// <summary>
    /// Structured logger; it never receives a secret value.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the store.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    public ContaboSecretStore(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Stores a value under a name, replacing the value of a secret that already has the name.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="name">The secret name.</param>
    /// <param name="kind">The kind of secret.</param>
    /// <param name="value">The value; never logged.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The id of the secret, or a refusal.</returns>
    public async Task<ContaboResult<ContaboId>> SaveAsync(
        IContaboApi api,
        string name,
        ContaboSecretKind kind,
        string value,
        CancellationToken ct)
    {
        var found = await api.FindSecretsAsync(name, ct);
        if (found.Failure is { } failure)
        {
            return ContaboResult<ContaboId>.Fail(failure);
        }

        if (found.Value.Count == 0)
        {
            return await api.CreateSecretAsync(name, kind, value, ct);
        }

        // The lowest id is the one written first; one secret per name is all a retry may leave, so a stray copy that a
        // racing first attempt created is used no further and deleted when the service is terminated.
        var secret = found.Value.MinBy(id => id.Value) ?? found.Value[0];
        var updated = await api.UpdateSecretAsync(secret.Value, value, ct);
        return updated.Failure is { } refused ? ContaboResult<ContaboId>.Fail(refused) : ContaboResult<ContaboId>.Accept(secret);
    }

    /// <summary>
    /// Deletes every secret of a service. A secret that is already gone is fine.
    /// </summary>
    /// <param name="api">The account.</param>
    /// <param name="serviceId">The host's service id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or the first refusal other than a missing secret.</returns>
    public async Task<ContaboResult> DeleteAllAsync(IContaboApi api, int serviceId, CancellationToken ct)
    {
        foreach (var name in new[] { ContaboSecretNames.RootPassword(serviceId), ContaboSecretNames.SshKey(serviceId) })
        {
            var found = await api.FindSecretsAsync(name, ct);
            if (found.Failure is { } failure)
            {
                return ContaboResult.Fail(failure);
            }

            foreach (var secret in found.Value)
            {
                var deleted = await api.DeleteSecretAsync(secret.Value, ct);
                if (deleted.Failure is { } refused && refused != ContaboFailure.NotFound)
                {
                    return ContaboResult.Fail(refused);
                }
            }

            _logger.LogInformation(
                "Contabo removed {Count} stored secret(s) of service {ServiceId}.",
                found.Value.Count,
                serviceId);
        }

        return ContaboResult.Accept();
    }
}
