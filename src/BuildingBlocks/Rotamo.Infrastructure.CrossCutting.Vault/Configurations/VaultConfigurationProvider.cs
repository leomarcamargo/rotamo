using Microsoft.Extensions.Configuration;
using Rotamo.Infrastructure.CrossCutting.Vault.Abstractions;
using Rotamo.Infrastructure.CrossCutting.Vault.Options;

namespace Rotamo.Infrastructure.CrossCutting.Vault.Configurations;

/// <summary>
/// Loads the configured vault secrets as configuration values and reloads them periodically. The first load is tried
/// <see cref="VaultOptions.StartupAttempts"/> times, because the vault may still be seeding when a service starts, and
/// fails the application start when none works; later failures keep the previous values.
/// </summary>
public sealed class VaultConfigurationProvider : ConfigurationProvider, IDisposable
{
    private readonly VaultOptions _vaultOptions;
    private readonly IVaultSecretReader _vaultSecretReader;
    private readonly Action<Exception>? _reloadFailed;
    private readonly CancellationTokenSource _stop = new();
    private bool _reloadStarted;

    /// <summary>Creates the provider.</summary>
    /// <param name="vaultOptions">The vault settings.</param>
    /// <param name="vaultSecretReader">The secret reader.</param>
    /// <param name="reloadFailed">Called when a periodic reload fails.</param>
    public VaultConfigurationProvider(
        VaultOptions vaultOptions,
        IVaultSecretReader vaultSecretReader,
        Action<Exception>? reloadFailed = null)
    {
        ArgumentNullException.ThrowIfNull(vaultOptions);
        ArgumentNullException.ThrowIfNull(vaultSecretReader);

        _vaultOptions = vaultOptions;
        _vaultSecretReader = vaultSecretReader;
        _reloadFailed = reloadFailed;
    }

    /// <inheritdoc />
    public override void Load()
    {
        Data = ReadFirstTimeAsync(_stop.Token).GetAwaiter().GetResult();

        if (!_reloadStarted && _vaultOptions.ReloadInterval > TimeSpan.Zero)
        {
            _reloadStarted = true;
            _ = Task.Run(ReloadLoopAsync);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        _vaultSecretReader.Dispose();
    }

    private async Task<Dictionary<string, string?>> ReadFirstTimeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await ReadAllAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException && attempt < _vaultOptions.StartupAttempts)
            {
                await Task.Delay(_vaultOptions.StartupRetryDelay, cancellationToken);
            }
        }
    }

    private async Task<Dictionary<string, string?>> ReadAllAsync(CancellationToken cancellationToken)
    {
        var data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var path in _vaultOptions.Paths)
        {
            var secret = await _vaultSecretReader.ReadAsync(_vaultOptions.MountPoint, path, cancellationToken);
            foreach (var (key, value) in secret)
            {
                data[key] = value;
            }
        }

        return data;
    }

    private async Task ReloadLoopAsync()
    {
        using var timer = new PeriodicTimer(_vaultOptions.ReloadInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(_stop.Token))
            {
                try
                {
                    var data = await ReadAllAsync(_stop.Token);
                    if (!data.OrderBy(pair => pair.Key, StringComparer.Ordinal).SequenceEqual(Data.OrderBy(pair => pair.Key, StringComparer.Ordinal)))
                    {
                        Data = data;
                        OnReload();
                    }
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    _reloadFailed?.Invoke(exception);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Disposed: the loop ends.
        }
    }
}
