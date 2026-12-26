using Kick.Client.Generated;
using Kick.Client.Generated.Models.Endpoints;

namespace Kick.Client.Webhooks;

/// <summary>
/// Fetches and keeps the key Kick signs webhooks with. Kick can rotate it at any time, so a signature that does not
/// verify asks for the key again, at most once per <see cref="RefreshInterval"/>.
/// </summary>
/// <param name="fetch">Reads the key as PEM.</param>
/// <param name="timeProvider">The clock the interval is measured with. Defaults to the system clock.</param>
public sealed class KickPublicKeyProvider(
    Func<CancellationToken, Task<string>> fetch,
    TimeProvider? timeProvider = null
) : IDisposable
{
    /// <summary>The shortest time between two fetches, so forged requests cannot cause traffic to Kick.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);

    private readonly Func<CancellationToken, Task<string>> _fetch = fetch
        ?? throw new ArgumentNullException(nameof(fetch));
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _key;
    private long? _fetchedAt;

    /// <summary>Creates a provider that reads the key from the API's <c>public-key</c> endpoint.</summary>
    /// <param name="api">The API client. The endpoint needs no sign-in.</param>
    /// <param name="timeProvider">The clock the interval is measured with. Defaults to the system clock.</param>
    public static KickPublicKeyProvider FromApi(
        KickApiClient api,
        TimeProvider? timeProvider = null
    )
    {
        ArgumentNullException.ThrowIfNull(api);
        return new KickPublicKeyProvider(
            async ct =>
            {
                GetPublicKeyResponse? response = await api
                    .Public.V1.PublicKey.GetAsync(cancellationToken: ct)
                    .ConfigureAwait(false);
                return response?.Data?.PublicKeyProp is { Length: > 0 } key
                    ? key
                    : throw new InvalidOperationException("Kick returned no public key.");
            },
            timeProvider
        );
    }

    /// <summary>The key as PEM, fetched on first use.</summary>
    /// <param name="ct">Cancels the request.</param>
    public async ValueTask<string> GetAsync(CancellationToken ct = default) =>
        Volatile.Read(ref _key) ?? await FetchAsync(stale: null, ct).ConfigureAwait(false);

    /// <summary>The key after one that did not verify a signature.</summary>
    /// <param name="stale">The key that did not verify it.</param>
    /// <param name="ct">Cancels the request.</param>
    /// <returns><paramref name="stale"/> itself when Kick still uses it, or when it was fetched just now.</returns>
    public ValueTask<string> GetAfterAsync(string stale, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(stale);
        return new ValueTask<string>(FetchAsync(stale, ct));
    }

    /// <inheritdoc/>
    public void Dispose() => _gate.Dispose();

    private async Task<string> FetchAsync(string? stale, CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (
                _key is { } current
                && (
                    !string.Equals(current, stale, StringComparison.Ordinal)
                    || (
                        _fetchedAt is { } fetchedAt
                        && _time.GetElapsedTime(fetchedAt) < RefreshInterval
                    )
                )
            )
            {
                return current;
            }

            // Counted before the request, so a failing endpoint is not asked on every webhook either.
            _fetchedAt = _time.GetTimestamp();
            string key = await _fetch(ct).ConfigureAwait(false);
            Volatile.Write(ref _key, key);
            return key;
        }
        finally
        {
            _ = _gate.Release();
        }
    }
}
