using Lighthouse.Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Lets a test store a Team or a Portfolio it put on a connection without storing the connection itself: before a
    /// save, the connection of each new unit is added when no one stored it yet, and the unit takes its id. A context
    /// without this fails such a save on the foreign key.
    /// </summary>
    internal sealed class ConnectionsOfUnitsAreStoredFirst : SaveChangesInterceptor
    {
        public static readonly ConnectionsOfUnitsAreStoredFirst Instance = new();

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            StoreTheConnectionsOfNewUnits(eventData.Context!);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            StoreTheConnectionsOfNewUnits(eventData.Context!);
            return ValueTask.FromResult(result);
        }

        private static void StoreTheConnectionsOfNewUnits(DbContext context)
        {
            var newUnits = context.ChangeTracker.Entries<WorkTrackingSystemOptionsOwner>()
                .Where(entry => entry.State == EntityState.Added)
                .ToList();

            foreach (var unit in newUnits)
            {
                if (unit.Entity.StoredOn is { } connection && !WasMovedByItsId(unit.Entity, connection))
                {
                    AddItUnlessItIsStored(context, connection);

                    // While the database has yet to give the connection its id, the unit carries the same placeholder.
                    var id = context.Entry(connection).Property(stored => stored.Id);
                    var connectionId = unit.Property(stored => stored.WorkTrackingSystemConnectionId);
                    connectionId.CurrentValue = id.CurrentValue;
                    connectionId.IsTemporary = id.IsTemporary;
                }
            }
        }

        private static bool WasMovedByItsId(WorkTrackingSystemOptionsOwner unit, WorkTrackingSystemConnection connection)
            => unit.WorkTrackingSystemConnectionId != 0 && unit.WorkTrackingSystemConnectionId != connection.Id;

        private static void AddItUnlessItIsStored(DbContext context, WorkTrackingSystemConnection connection)
        {
            var isStored = context.Entry(connection).State != EntityState.Detached
                || (connection.Id != 0 && context.Set<WorkTrackingSystemConnection>().Any(stored => stored.Id == connection.Id));

            if (!isStored)
            {
                context.Add(connection);
            }
        }
    }
}
