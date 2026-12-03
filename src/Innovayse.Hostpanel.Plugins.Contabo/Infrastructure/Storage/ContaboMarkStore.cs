using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Contabo.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Infrastructure.Storage;

/// <summary>
/// Keeps the marks of the instances in the host's plugin store. A mark is a key that is present or absent, named by
/// <see cref="ContaboMarkKeys"/>.
/// </summary>
internal sealed class ContaboMarkStore : IContaboMarks
{
    /// <summary>
    /// The plugin-wide store the host provides, scoped to this plugin alone.
    /// </summary>
    private readonly IPluginStore _store;

    /// <summary>
    /// Initializes the store of marks.
    /// </summary>
    /// <param name="store">The plugin-wide store the host provides.</param>
    public ContaboMarkStore(IPluginStore store)
    {
        _store = store;
    }

    /// <inheritdoc/>
    public async Task<bool> IsSetAsync(long id, ContaboMark mark, CancellationToken ct)
    {
        return await _store.GetAsync(ContaboMarkKeys.For(id, mark), ct) is not null;
    }

    /// <inheritdoc/>
    public async Task SetAsync(long id, ContaboMark mark, bool present, CancellationToken ct)
    {
        var key = ContaboMarkKeys.For(id, mark);
        if (present)
        {
            await _store.SetAsync(key, ContaboMarkKeys.SetValue, ct);
        }
        else
        {
            _ = await _store.RemoveAsync(key, ct);
        }
    }
}
