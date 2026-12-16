
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OrderManagement.Api.Entities;

namespace OrderManagement.Tests.Integration;

public class OrderUpdateBarrierInterceptor : SaveChangesInterceptor
{
    private int _updateCount;

    private readonly TaskCompletionSource<bool> _bothRequestsReady =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public override async ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;

        var isOrderModified = context?
            .ChangeTracker
            .Entries<Order>()
            .Any(entry => entry.State == EntityState.Modified) == true;

        if (isOrderModified)
        {
            if (Interlocked.Increment(ref _updateCount) == 2)
            {
                _bothRequestsReady.TrySetResult(true);
            }

            await _bothRequestsReady.Task.WaitAsync(
                TimeSpan.FromSeconds(15),
                cancellationToken);
        }

        return result;
    }
}
