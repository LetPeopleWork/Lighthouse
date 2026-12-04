using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    public class FeatureStateTransitionRepositoryTest : RepositoryAdapterFixture
    {
        [Test]
        public async Task TransitionsOfFeatures_OneFeature_ReadsItsTransitionsAndNoOthers_Tracked()
        {
            var asked = await GivenPersistedFeature("F-asked");
            var other = await GivenPersistedFeature("F-other");
            var subject = CreateSubject();
            var seeded = new[]
            {
                Transition(asked.Id, "To Do", "Doing", 1),
                Transition(other.Id, "To Do", "Doing", 2),
                Transition(asked.Id, "Doing", "Done", 3),
            };
            foreach (var transition in seeded)
            {
                subject.Add(transition);
            }

            await subject.Save();
            var expected = seeded.Where(transition => transition.FeatureId == asked.Id).Select(transition => (transition.ToState, transition.TransitionedAt));

            var reading = AFreshContext();
            var read = new FeatureStateTransitionRepository(reading, Mock.Of<ILogger<FeatureStateTransitionRepository>>()).TransitionsOfFeatures([asked.Id]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.Select(transition => (transition.ToState, transition.TransitionedAt)), Is.EquivalentTo(expected));
                Assert.That(read.Select(transition => reading.Entry(transition).State), Has.All.EqualTo(EntityState.Unchanged));
            }
        }

        [Test]
        public async Task TransitionsOfFeatures_AFeatureWithNoTransitions_ReadsNone()
        {
            var quiet = await GivenPersistedFeature("F-quiet");
            var moved = await GivenPersistedFeature("F-moved");
            var subject = CreateSubject();
            subject.Add(Transition(moved.Id, "To Do", "Doing", 1));
            await subject.Save();

            Assert.That(subject.TransitionsOfFeatures([quiet.Id]), Is.Empty);
        }

        private static FeatureStateTransition Transition(int featureId, string fromState, string toState, int day)
            => new() { FeatureId = featureId, FromState = fromState, ToState = toState, TransitionedAt = new DateTime(2026, 5, day, 8, 0, 0, DateTimeKind.Utc) };

        private async Task<Feature> GivenPersistedFeature(string referenceId)
        {
            var feature = new Feature { ReferenceId = referenceId, Name = referenceId, Order = "1", Type = "Feature" };
            DatabaseContext.Features.Add(feature);
            await DatabaseContext.SaveChangesAsync();
            return feature;
        }

        private FeatureStateTransitionRepository CreateSubject()
        {
            return new FeatureStateTransitionRepository(DatabaseContext, Mock.Of<ILogger<FeatureStateTransitionRepository>>());
        }
    }
}
