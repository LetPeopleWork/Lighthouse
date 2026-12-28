using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    public class UpperUnitItemsByIdTest : RepositoryAdapterFixture
    {
        [Test]
        public async Task ReadsAnAskedItemForTheUpperUnitThatHoldsItAndForNoOther()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var holder = new Portfolio { Name = "Holder", StoredOn = connection };
            var other = new Portfolio { Name = "Other", StoredOn = connection };
            var item = new Feature { ReferenceId = "F-1", Name = "F-1", Order = "1" };
            item.IsHeldBy(holder);
            DatabaseContext.AddRange(holder, other, item);
            await DatabaseContext.SaveChangesAsync();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(DatabaseContext);

            var features = new FeatureRepository(AFreshContext(), FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>());
            var subject = new UpperUnitItems(features, null!, null!, null!, null!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.Numbered(holder, [item.Id]).Select(read => read.ReferenceId), Is.EqualTo(new[] { item.ReferenceId }));
                Assert.That(subject.Numbered(other, [item.Id]), Is.Empty);
            }
        }
    }
}
