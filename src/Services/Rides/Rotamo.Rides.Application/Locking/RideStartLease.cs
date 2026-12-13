using Medallion.Threading;
using Rotamo.Rides.Application.Services.Abstractions;

namespace Rotamo.Rides.Application.Locking;

/// <summary>
/// The vehicle and account locks held by one ride start. Its <see cref="Token"/> is cancelled when the caller cancels
/// or when either lock is lost, so the operation stops instead of running without the guarantee. A lease may hold no
/// locks when the lock store failed: the database then keeps the rule alone.
/// </summary>
public sealed class RideStartLease : IAsyncDisposable
{
    private readonly IDistributedSynchronizationHandle? _vehicleHandle;
    private readonly IDistributedSynchronizationHandle? _accountHandle;
    private readonly ILockReleaseService? _lockReleaseService;
    private readonly CancellationTokenSource _linkedSource;

    /// <summary>Creates a lease over two locks that are already held.</summary>
    /// <param name="vehicleHandle">The handle of the vehicle lock.</param>
    /// <param name="accountHandle">The handle of the account lock.</param>
    /// <param name="lockReleaseService">Releases the locks without throwing.</param>
    /// <param name="cancellationToken">The token of the caller.</param>
    public RideStartLease(
        IDistributedSynchronizationHandle vehicleHandle,
        IDistributedSynchronizationHandle accountHandle,
        ILockReleaseService lockReleaseService,
        CancellationToken cancellationToken)
    {
        _vehicleHandle = vehicleHandle;
        _accountHandle = accountHandle;
        _lockReleaseService = lockReleaseService;
        _linkedSource = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            vehicleHandle.HandleLostToken,
            accountHandle.HandleLostToken);
    }

    private RideStartLease(CancellationToken cancellationToken) =>
        _linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

    /// <summary>Gets a value indicating whether the lease holds no locks because the lock store failed.</summary>
    public bool IsWithoutLocks => _vehicleHandle is null;

    /// <summary>Creates a lease that holds no locks, for a start that runs on the database guarantee alone.</summary>
    /// <param name="cancellationToken">The token of the caller.</param>
    /// <returns>The lease.</returns>
    public static RideStartLease WithoutLocks(CancellationToken cancellationToken) =>
        new(cancellationToken);

    /// <summary>Gets the token that the whole operation has to observe.</summary>
    public CancellationToken Token => _linkedSource.Token;

    /// <summary>Gets a value indicating whether one of the locks was lost while it was held.</summary>
    public bool IsLockLost =>
        _vehicleHandle?.HandleLostToken.IsCancellationRequested == true ||
        _accountHandle?.HandleLostToken.IsCancellationRequested == true;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _linkedSource.Dispose();

        if (_lockReleaseService is null || _accountHandle is null || _vehicleHandle is null)
            return;

        // Released in the reverse order of acquisition. One failed release does not keep the other lock held.
        await _lockReleaseService.TryReleaseAsync(_accountHandle);
        await _lockReleaseService.TryReleaseAsync(_vehicleHandle);
    }
}
