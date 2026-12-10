using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Lets a test ask a Team or a Portfolio it read from the database for its connection. The connection is read by the
    /// id the unit stores, from the context that read the unit, and only when a test asks for it.
    /// </summary>
    internal sealed class UnitsReadKnowTheirConnection : IMaterializationInterceptor
    {
        public static readonly UnitsReadKnowTheirConnection Instance = new();

        public object InitializedInstance(MaterializationInterceptionData materializationData, object entity)
        {
            if (entity is WorkTrackingSystemOptionsOwner unit && materializationData.Context is LighthouseAppContext context)
            {
                UnitOnAConnection.RememberHowToReadTheConnectionOf(unit, () => TheConnectionOf(unit, context));
            }

            return entity;
        }

        private static WorkTrackingSystemConnection TheConnectionOf(WorkTrackingSystemOptionsOwner unit, LighthouseAppContext context)
            => context.WorkTrackingSystemConnections
                .Include(connection => connection.Options)
                .Include(connection => connection.AdditionalFieldDefinitions)
                .Include(connection => connection.WriteBackMappingDefinitions)
                .Single(connection => connection.Id == unit.WorkTrackingSystemConnectionId);
    }
}
