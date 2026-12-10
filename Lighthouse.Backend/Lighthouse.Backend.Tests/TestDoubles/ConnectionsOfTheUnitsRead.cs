using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// A connection reader for a test that hands out its units from mocks: it finds the connection of a unit one of the
    /// mocks has handed out, the one the test put the unit on, or a bare one with that id. It finds no other connection.
    /// </summary>
    public static class ConnectionsOfTheUnitsRead
    {
        public static IConnectionReader Of(params Mock[] unitSources)
        {
            var reader = new Mock<IConnectionReader>();
            reader.Setup(connections => connections.Find(It.IsAny<int>())).Returns((int id) => Find(id, unitSources));
            return reader.Object;
        }

        private static WorkTrackingSystemConnection? Find(int connectionId, Mock[] unitSources)
        {
            var unit = unitSources
                .SelectMany(source => source.Invocations)
                .Select(invocation => invocation.ReturnValue)
                .OfType<WorkTrackingSystemOptionsOwner>()
                .LastOrDefault(unit => unit.WorkTrackingSystemConnectionId == connectionId);

            return unit is { StoredOn: { } connection } && connection.Id == connectionId
                ? connection
                : unit is null ? null : new WorkTrackingSystemConnection { Id = connectionId };
        }
    }
}
