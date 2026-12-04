using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    public class ConnectionHealthVerdictRepositoryTest : RepositoryAdapterFixture
    {
        [Test]
        public async Task VerdictOf_ReadsTheVerdictOfThatConnectionAndNoOtherOne()
        {
            var connections = await GivenConnections("Jira", "Azure", "Linear");
            var seeded = new[]
            {
                AVerdict(connections[0], ConnectionHealthState.Healthy, "ok"),
                AVerdict(connections[1], ConnectionHealthState.AuthenticationFailed, "rejected"),
                AVerdict(connections[2], ConnectionHealthState.Unreachable, "down"),
            };
            var subject = CreateSubject();
            Array.ForEach(seeded, subject.Add);
            await subject.Save();

            var read = new ConnectionHealthVerdictRepository(AFreshContext(), Mock.Of<ILogger<ConnectionHealthVerdictRepository>>()).VerdictOf(connections[1]);

            Assert.That(read, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.WorkTrackingSystemConnectionId, Is.EqualTo(connections[1]));
                Assert.That(read.State, Is.EqualTo(ConnectionHealthState.AuthenticationFailed));
                Assert.That(read.Code, Is.EqualTo("rejected"));
            }
        }

        [Test]
        public async Task VerdictOf_ReadsTheVerdictTracked()
        {
            var connections = await GivenConnections("Jira");
            var subject = CreateSubject();
            subject.Add(AVerdict(connections[0], ConnectionHealthState.Healthy, "ok"));
            await subject.Save();

            var reading = AFreshContext();
            var read = new ConnectionHealthVerdictRepository(reading, Mock.Of<ILogger<ConnectionHealthVerdictRepository>>()).VerdictOf(connections[0]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read, Is.Not.Null);
                Assert.That(reading.Entry(read!).State, Is.EqualTo(EntityState.Unchanged));
            }
        }

        [Test]
        public async Task VerdictOf_ConnectionWithoutVerdict_ReturnsNull()
        {
            var connections = await GivenConnections("Jira", "Azure");
            var subject = CreateSubject();
            subject.Add(AVerdict(connections[0], ConnectionHealthState.Healthy, "ok"));
            await subject.Save();

            Assert.That(CreateSubject().VerdictOf(connections[1]), Is.Null);
        }

        // The lookup of one throws on two matches; the unique index is what keeps a second one from ever being stored.
        [Test]
        public async Task A_second_verdict_for_one_connection_is_refused_by_the_database()
        {
            var connections = await GivenConnections("Jira");
            var subject = CreateSubject();
            subject.Add(AVerdict(connections[0], ConnectionHealthState.Healthy, "ok"));
            subject.Add(AVerdict(connections[0], ConnectionHealthState.Unreachable, "down"));

            await Assert.ThatAsync(subject.Save, Throws.TypeOf<DbUpdateException>());
        }

        private async Task<int[]> GivenConnections(params string[] names)
        {
            var connections = names
                .Select(name => new WorkTrackingSystemConnection { Name = name, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps })
                .ToList();
            DatabaseContext.WorkTrackingSystemConnections.AddRange(connections);
            await DatabaseContext.SaveChangesAsync();

            return [.. connections.Select(connection => connection.Id)];
        }

        private static ConnectionHealthVerdict AVerdict(int connectionId, ConnectionHealthState state, string code)
            => new()
            {
                WorkTrackingSystemConnectionId = connectionId,
                State = state,
                Code = code,
                Message = code,
                ObservedAt = new DateTime(2026, 7, 9, 8, 0, 0, DateTimeKind.Utc),
            };

        private ConnectionHealthVerdictRepository CreateSubject()
            => new(DatabaseContext, Mock.Of<ILogger<ConnectionHealthVerdictRepository>>());
    }
}
