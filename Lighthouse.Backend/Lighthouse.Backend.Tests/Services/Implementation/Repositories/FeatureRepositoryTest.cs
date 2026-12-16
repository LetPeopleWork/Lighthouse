using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.API.Integration.OnlyFeaturesAsParentCandidates;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    public class FeatureRepositoryTest : RepositoryAdapterFixture
    {
        // ForecastService consumes this sequence to decide which Features a team's simulated throughput lands on.
        private static readonly string[] LadderOrder = ["0", "1", "2", "2", "3", "", "", "abc"];
        private static readonly string[] LadderReferenceIds = ["F-3", "F-empty-a", "F-1", "F-2a", "F-2b", "F-abc", "F-empty-b", "F-0"];
        private static readonly string[] JustAtlas = ["Atlas"];
        private static readonly string[] LadderOrderOfFourFeatures = ["0", "1", "3", "abc"];
        private static readonly string[] AtlasFeaturesInForecastOrder = ["F-1", "F-2", "F-3"];
        private static readonly string[] JustTheSharedFeature = ["F-shared"];
        private static readonly string[] LadderOrderWithoutTheBug = ["1", "2", "2", "3", "", "", "abc"];

        [Test]
        public async Task GetAll_OrdersFeaturesByTheFeatureComparerLadder()
        {
            var subject = await GivenTheLadderFixture();

            var orders = subject.GetAll().Select(feature => feature.Order).ToList();

            Assert.That(orders, Is.EqualTo(LadderOrder));
        }

        // Ties must resolve the same way on every read, or rows swap between reads.
        [Test]
        public async Task GetAll_FeaturesTiedOnOrder_ComeBackInAscendingId()
        {
            var subject = await GivenTheLadderFixture();

            var all = subject.GetAll().ToList();

            var tiedOnTwo = all.Where(feature => feature.Order == "2").Select(feature => feature.Id).ToList();
            var tiedOnEmptyOrder = all.Where(feature => string.IsNullOrEmpty(feature.Order)).Select(feature => feature.Id).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tiedOnTwo, Has.Count.EqualTo(2));
                Assert.That(tiedOnTwo, Is.Ordered.Ascending);
                Assert.That(tiedOnEmptyOrder, Has.Count.EqualTo(2));
                Assert.That(tiedOnEmptyOrder, Is.Ordered.Ascending);
            }
        }

        [Test]
        public async Task GetAllByPredicate_AppliesTheSameOrderingToTheFilteredSet()
        {
            var subject = await GivenTheLadderFixture();

            var matching = subject.FeaturesWithIds([.. DatabaseContext.Features.Where(feature => feature.Type == "Feature").Select(feature => feature.Id)]).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(matching.Select(feature => feature.Order).ToList(), Is.EqualTo(LadderOrderWithoutTheBug));
                Assert.That(matching.Where(feature => feature.Order == "2").Select(feature => feature.Id).ToList(), Is.Ordered.Ascending);
            }
        }

        [Test]
        public async Task GetById_ReturnsTheFeatureWithThatId()
        {
            var subject = await GivenTheLadderFixture();
            var expected = subject.GetAll().Single(feature => feature.ReferenceId == "F-abc");

            var found = subject.GetById(expected.Id);

            Assert.That(found, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(found.Id, Is.EqualTo(expected.Id));
                Assert.That(found.Order, Is.EqualTo("abc"));
            }
        }

        [Test]
        public async Task FeatureWithReferenceId_ReturnsTheSingleFeatureHoldingIt()
        {
            var subject = await GivenTheLadderFixture();

            var found = subject.FeatureWithReferenceId("F-2b");

            Assert.That(found, Is.Not.Null);
            Assert.That(found.Order, Is.EqualTo("2"));
        }

        [Test]
        public async Task FeatureWithReferenceId_NoFeatureHoldsIt_ReturnsNull()
        {
            var subject = await GivenTheLadderFixture();

            var found = subject.FeatureWithReferenceId("F-missing");

            Assert.That(found, Is.Null);
        }

        [Test]
        public async Task FeatureWithReferenceId_TwoFeaturesHoldIt_Throws()
        {
            var subject = await GivenTheLadderFixture();
            subject.Add(AFeature("F-2b", "7", "Feature"));
            await subject.Save();

            Assert.Throws<InvalidOperationException>(() => subject.FeatureWithReferenceId("F-2b"));
        }

        [Test]
        public async Task FeatureWithReferenceId_ReadsTheFeatureWithItsPortfolios_Tracked()
        {
            var writer = CreateSubject();
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var portfolio = new Portfolio { Name = "Atlas", StoredOn = connection };
            var feature = AFeature("F-held", "1", "Feature");
            feature.UpperUnits.Add(portfolio);
            writer.Add(feature);
            await writer.Save();

            var reading = AFreshContext();
            var found = new FeatureRepository(reading, FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>()).FeatureWithReferenceId("F-held");

            Assert.That(found, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(found.UpperUnits.Select(held => held.Name), Is.EqualTo(JustAtlas));
                Assert.That(reading.Entry(found).State, Is.EqualTo(Microsoft.EntityFrameworkCore.EntityState.Unchanged));
            }
        }

        [Test]
        public async Task FeaturesWithIds_ReadsOnlyTheFeaturesHoldingThoseIds_InForecastOrder()
        {
            var subject = await GivenTheLadderFixture();
            string[] asked = ["F-abc", "F-3", "F-0", "F-1"];
            var askedIds = DatabaseContext.Features.AsEnumerable().Where(feature => asked.Contains(feature.ReferenceId)).Select(feature => feature.Id).ToList();

            var read = subject.FeaturesWithIds([.. askedIds, 9999]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(askedIds, Has.Count.EqualTo(asked.Length));
                Assert.That(read.Select(feature => feature.Order), Is.EqualTo(LadderOrderOfFourFeatures));
                Assert.That(read.Select(feature => feature.Id), Is.EquivalentTo(askedIds));
            }
        }

        [Test]
        public async Task FeaturesWithIds_NoIdIsHeld_ReadsNothing()
        {
            var subject = await GivenTheLadderFixture();

            Assert.That(subject.FeaturesWithIds([9999]), Is.Empty);
        }

        [Test]
        public async Task FeaturesWithIds_ReadsEachFeatureWithItsPortfolios_Tracked()
        {
            var writer = CreateSubject();
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var portfolio = new Portfolio { Name = "Atlas", StoredOn = connection };
            var feature = AFeature("F-held", "1", "Feature");
            feature.UpperUnits.Add(portfolio);
            writer.Add(feature);
            await writer.Save();

            var reading = AFreshContext();
            var read = new FeatureRepository(reading, FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>()).FeaturesWithIds([feature.Id]);

            Assert.That(read, Has.Count.EqualTo(1));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(read[0].UpperUnits.Select(held => held.Name), Is.EqualTo(JustAtlas));
                Assert.That(reading.Entry(read[0]).State, Is.EqualTo(Microsoft.EntityFrameworkCore.EntityState.Unchanged));
            }
        }

        [Test]
        public async Task FeaturesWithReferenceIds_ReadsOnlyTheFeaturesHoldingThoseReferenceIds_InForecastOrder()
        {
            var subject = await GivenTheLadderFixture();

            var read = subject.FeaturesWithReferenceIds(["F-abc", "F-3", "F-0", "F-1", "F-missing"]);

            Assert.That(read.Select(feature => feature.Order), Is.EqualTo(LadderOrderOfFourFeatures));
        }

        [Test]
        public async Task FeaturesWithReferenceIds_NoReferenceIdIsAsked_ReadsNothing()
        {
            var subject = await GivenTheLadderFixture();

            Assert.That(subject.FeaturesWithReferenceIds([]), Is.Empty);
        }

        [Test]
        public async Task EveryFeatureOfPortfolio_ReadsOnlyThatPortfoliosFeatures_InForecastOrder_WithTheirPortfolios()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var atlas = new Portfolio { Name = "Atlas", StoredOn = connection };
            var borealis = new Portfolio { Name = "Borealis", StoredOn = connection };
            var seeded = new[]
            {
                (Reference: "F-3", Order: "3", Owner: atlas),
                (Reference: "F-other", Order: "1", Owner: borealis),
                (Reference: "F-1", Order: "1", Owner: atlas),
                (Reference: "F-2", Order: "2", Owner: atlas),
            };
            var writer = CreateSubject();
            var stored = new List<(Feature Feature, Portfolio Owner)>();
            foreach (var (reference, order, owner) in seeded)
            {
                var feature = AFeature(reference, order, "Feature");
                feature.UpperUnits.Add(owner);
                writer.Add(feature);
                stored.Add((feature, owner));
            }
            await writer.Save();
            foreach (var (feature, owner) in stored)
            {
                await GivenTheUpperUnitHolds(owner, feature);
            }
            var atlasId = DatabaseContext.Portfolios.Single(portfolio => portfolio.Name == "Atlas").Id;

            var reading = AFreshContext();
            var read = new FeatureRepository(reading, FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>()).EveryFeatureOfPortfolio(atlasId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.Select(feature => feature.ReferenceId), Is.EqualTo(AtlasFeaturesInForecastOrder));
                Assert.That(read.SelectMany(feature => feature.UpperUnits).Select(held => held.Name), Has.All.EqualTo("Atlas"));
            }
        }

        [Test]
        public async Task EveryFeatureOfPortfolio_AFeatureOfTwoUpperUnits_IsReadOnlyByItsHolder()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var atlas = new Portfolio { Name = "Atlas", StoredOn = connection };
            var borealis = new Portfolio { Name = "Borealis", StoredOn = connection };
            var shared = AFeature("F-shared", "1", "Feature");
            shared.UpperUnits.Add(atlas);
            shared.UpperUnits.Add(borealis);
            var writer = CreateSubject();
            writer.Add(shared);
            await writer.Save();
            await GivenTheUpperUnitHolds(borealis, shared);

            var subject = new FeatureRepository(AFreshContext(), FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.EveryFeatureOfPortfolio(borealis.Id).Select(feature => feature.ReferenceId), Is.EqualTo(JustTheSharedFeature));
                Assert.That(subject.EveryFeatureOfPortfolio(atlas.Id), Is.Empty);
            }
        }

        [Test]
        public async Task GetAllReferenceIds_ListsTheReferenceIdOfEveryStoredFeature()
        {
            var subject = await GivenTheLadderFixture();

            var referenceIds = subject.GetAllReferenceIds();

            Assert.That(referenceIds, Is.EquivalentTo(LadderReferenceIds));
        }

        [Test]
        public void GetById_NoSuchId_ReturnsNull()
        {
            var subject = CreateSubject();

            Assert.That(subject.GetById(42), Is.Null);
        }

        /// <summary>
        /// The one read a refresh makes to learn which candidates are Features this instance holds. It covers
        /// every Portfolio and the level above their Features alike, because any stored Feature counts.
        /// </summary>
        [Test]
        [Category("story-6301-only-features-as-parent-candidates")]
        [Category("slice-01")]
        public async Task The_stored_Feature_snapshot_holds_every_Feature_with_its_created_date_the_level_above_included()
        {
            var subject = CreateSubject();
            subject.Add(AFeatureCreatedOn("PAY-88", TheFirstOfNovember));
            subject.Add(AFeatureCreatedOn("PAY-7", TheFifteenthOfJanuary, isTheLevelAbove: true));
            await subject.Save();

            var snapshot = subject.GetStoredFeatureCreatedDates();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot.CreatedDateOf("PAY-88"), Is.EqualTo(TheFirstOfNovember), "A Portfolio's own Feature, with the date the pick falls back on.");
                Assert.That(snapshot.CreatedDateOf("PAY-7"), Is.EqualTo(TheFifteenthOfJanuary), "The level above is stored as a Feature too, and counts as one.");
                Assert.That(snapshot.Holds("INC-5531"), Is.False, "An issue Lighthouse never stored is not a Feature it holds.");
            }
        }

        /// <summary>
        /// One reference id can be stored more than once. The earliest date that is actually known wins, and
        /// the empty date Jira sends for some migrated issues is not a known one.
        /// </summary>
        [Test]
        [Category("story-6301-only-features-as-parent-candidates")]
        [Category("slice-01")]
        [Category("edge")]
        public async Task A_reference_id_stored_twice_keeps_its_earliest_known_created_date()
        {
            var subject = CreateSubject();
            subject.Add(AFeatureCreatedOn("PAY-88", TheFifteenthOfJanuary));
            subject.Add(AFeatureCreatedOn("PAY-88", DateTime.MinValue));
            subject.Add(AFeatureCreatedOn("PAY-88", TheFirstOfNovember, isTheLevelAbove: true));
            await subject.Save();

            var snapshot = subject.GetStoredFeatureCreatedDates();

            Assert.That(snapshot.CreatedDateOf("PAY-88"), Is.EqualTo(TheFirstOfNovember),
                "Read at face value, the empty date would make this Feature the oldest of all and hand it every tie.");
        }

        /// <summary>
        /// A Feature whose only stored date is the empty one Jira sends for some migrated issues is still a
        /// Feature this instance holds. Dropping it would refuse it as a parent for want of a date.
        /// </summary>
        [Test]
        [Category("story-6301-only-features-as-parent-candidates")]
        [Category("slice-01")]
        [Category("edge")]
        public async Task A_Feature_with_only_an_empty_created_date_is_held_with_no_known_date()
        {
            var subject = CreateSubject();
            subject.Add(AFeatureCreatedOn("PAY-88", DateTime.MinValue));
            await subject.Save();

            var snapshot = subject.GetStoredFeatureCreatedDates();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot.Holds("PAY-88"), Is.True, "A missing date says nothing about whether the Feature is stored.");
                Assert.That(snapshot.CreatedDateOf("PAY-88"), Is.Null, "The empty date is not a known one.");
            }
        }

        [Test]
        public async Task EarliestClosedDateOfPortfolio_IsTheEarliestCloseOfThatPortfoliosFeatures_AndNullWhenNoneIsClosed()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var portfolios = new[]
            {
                new Portfolio { Name = "Atlas", StoredOn = connection },
                new Portfolio { Name = "Borealis", StoredOn = connection },
                new Portfolio { Name = "Quiet", StoredOn = connection },
            };
            var random = new Random(6378);
            var seeded = Enumerable.Range(1, 12)
                .Select(number =>
                {
                    var feature = AFeature($"F-{number}", "1", "Feature");
                    feature.ClosedDate = random.Next(3) == 0 ? null : new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc).AddDays(random.Next(0, 90));
                    feature.UpperUnits.Add(portfolios[number % 2]);
                    return feature;
                })
                .ToList();
            var quietFeature = AFeature("F-quiet", "1", "Feature");
            quietFeature.UpperUnits.Add(portfolios[2]);
            seeded.Add(quietFeature);
            var writer = CreateSubject();
            seeded.ForEach(writer.Add);
            await writer.Save();
            foreach (var feature in seeded)
            {
                await GivenTheUpperUnitHolds(feature.UpperUnits[0], feature);
            }

            var idOf = (string name) => DatabaseContext.Portfolios.Single(portfolio => portfolio.Name == name).Id;
            var expectedAtlas = seeded.Where(feature => feature.UpperUnits[0] == portfolios[0] && feature.ClosedDate != null).Min(feature => feature.ClosedDate);
            var expectedBorealis = seeded.Where(feature => feature.UpperUnits[0] == portfolios[1] && feature.ClosedDate != null).Min(feature => feature.ClosedDate);

            var subject = new FeatureRepository(AFreshContext(), FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(expectedAtlas, Is.Not.EqualTo(expectedBorealis), "The seed must give the two portfolios different earliest closes.");
                Assert.That(subject.EarliestClosedDateOfPortfolio(idOf("Atlas")), Is.EqualTo(expectedAtlas));
                Assert.That(subject.EarliestClosedDateOfPortfolio(idOf("Borealis")), Is.EqualTo(expectedBorealis));
                Assert.That(subject.EarliestClosedDateOfPortfolio(idOf("Quiet")), Is.Null);
            }
        }

        [Test]
        public async Task EarliestClosedDateOfPortfolio_AFeatureOfTwoUpperUnits_CountsOnlyForItsHolder()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var atlas = new Portfolio { Name = "Atlas", StoredOn = connection };
            var borealis = new Portfolio { Name = "Borealis", StoredOn = connection };
            var shared = AFeature("F-shared", "1", "Feature");
            shared.ClosedDate = new DateTime(2026, 3, 5, 8, 0, 0, DateTimeKind.Utc);
            shared.UpperUnits.Add(atlas);
            shared.UpperUnits.Add(borealis);
            var writer = CreateSubject();
            writer.Add(shared);
            await writer.Save();
            await GivenTheUpperUnitHolds(atlas, shared);

            var subject = new FeatureRepository(AFreshContext(), FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.EarliestClosedDateOfPortfolio(atlas.Id), Is.EqualTo(shared.ClosedDate));
                Assert.That(subject.EarliestClosedDateOfPortfolio(borealis.Id), Is.Null);
            }
        }

        [Test]
        public async Task ClaimedButHeldElsewhere_NamesTheHolderOfEachItemTheUpperUnitReadsButAnotherHolds()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var atlas = new Portfolio { Name = "Atlas", StoredOn = connection };
            var borealis = new Portfolio { Name = "Borealis", StoredOn = connection };
            var heldByBorealis = AFeature("F-shared", "1", "Feature");
            heldByBorealis.UpperUnits.AddRange([atlas, borealis]);
            var heldByAtlas = AFeature("F-own", "2", "Feature");
            heldByAtlas.UpperUnits.Add(atlas);
            var heldByNobody = AFeature("F-new", "3", "Feature");
            heldByNobody.UpperUnits.Add(atlas);
            var onlyBorealis = AFeature("F-other", "4", "Feature");
            onlyBorealis.UpperUnits.Add(borealis);
            var writer = CreateSubject();
            new[] { heldByBorealis, heldByAtlas, heldByNobody, onlyBorealis }.ToList().ForEach(writer.Add);
            await writer.Save();
            await GivenTheUpperUnitHolds(borealis, heldByBorealis);
            await GivenTheUpperUnitHolds(atlas, heldByAtlas);
            await GivenTheUpperUnitHolds(borealis, onlyBorealis);

            var subject = new FeatureRepository(AFreshContext(), FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.ClaimedButHeldElsewhere(atlas.Id), Is.EqualTo(new Dictionary<string, int> { ["F-shared"] = borealis.Id }));
                Assert.That(subject.EveryFeatureClaimedBy(atlas.Id).Select(feature => feature.ReferenceId), Is.EqualTo(ClaimedByAtlasInForecastOrder),
                    "What the unit's query returns, whoever holds it.");
            }
        }

        [Test]
        public async Task TheStateReadsOfAnUpperUnit_ReadOnlyTheItemsItHolds_InTheirStateCategories()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var atlas = new Portfolio { Name = "Atlas", StoredOn = connection };
            var borealis = new Portfolio { Name = "Borealis", StoredOn = connection };
            var seeded = new[]
            {
                (Reference: "F-todo", Category: StateCategories.ToDo, Holder: atlas),
                (Reference: "F-doing", Category: StateCategories.Doing, Holder: atlas),
                (Reference: "F-done", Category: StateCategories.Done, Holder: atlas),
                (Reference: "F-unknown", Category: StateCategories.Unknown, Holder: atlas),
                (Reference: "F-elsewhere", Category: StateCategories.Done, Holder: borealis),
            };
            var writer = CreateSubject();
            var stored = new List<(Feature Feature, Portfolio Holder)>();
            foreach (var (reference, category, holder) in seeded)
            {
                var feature = AFeature(reference, (stored.Count + 1).ToString(), "Feature");
                feature.StateCategory = category;
                feature.UpperUnits.AddRange([atlas, borealis]);
                writer.Add(feature);
                stored.Add((feature, holder));
            }

            await writer.Save();
            foreach (var (feature, holder) in stored)
            {
                await GivenTheUpperUnitHolds(holder, feature);
            }

            var subject = new FeatureRepository(AFreshContext(), FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>());
            static IEnumerable<string> References(IReadOnlyList<Feature> read) => read.Select(feature => feature.ReferenceId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(References(subject.DoneFeaturesOfPortfolio(atlas.Id)), Is.EqualTo(OnlyDone));
                Assert.That(References(subject.DoingOrDoneFeaturesOfPortfolio(atlas.Id)), Is.EqualTo(DoingThenDone));
                Assert.That(References(subject.ToDoOrDoingFeaturesOfPortfolio(atlas.Id)), Is.EqualTo(ToDoThenDoing));
                Assert.That(References(subject.ToDoDoingOrDoneFeaturesOfPortfolio(atlas.Id)), Is.EqualTo(ToDoDoingThenDone));
            }
        }

        private static readonly string[] ClaimedByAtlasInForecastOrder = ["F-shared", "F-own", "F-new"];

        private static readonly string[] OnlyDone = ["F-done"];

        private static readonly string[] DoingThenDone = ["F-doing", "F-done"];

        private static readonly string[] ToDoThenDoing = ["F-todo", "F-doing"];

        private static readonly string[] ToDoDoingThenDone = ["F-todo", "F-doing", "F-done"];

        private static readonly DateTime TheFirstOfNovember = new(2025, 11, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime TheFifteenthOfJanuary = new(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        private static Feature AFeatureCreatedOn(string referenceId, DateTime createdDate, bool isTheLevelAbove = false)
            => new()
            {
                ReferenceId = referenceId,
                Name = referenceId,
                Order = "1",
                Type = "Epic",
                CreatedDate = createdDate,
                IsParentFeature = isTheLevelAbove,
            };

        private async Task<FeatureRepository> GivenTheLadderFixture()
        {
            var subject = CreateSubject();

            // Seeded out of ladder order so the ordering has something to do.
            subject.Add(AFeature("F-3", "3", "Feature"));
            subject.Add(AFeature("F-empty-a", "", "Feature"));
            subject.Add(AFeature("F-1", "1", "Feature"));
            subject.Add(AFeature("F-2a", "2", "Feature"));
            subject.Add(AFeature("F-2b", "2", "Feature"));
            subject.Add(AFeature("F-abc", "abc", "Feature"));
            subject.Add(AFeature("F-empty-b", "", "Feature"));
            subject.Add(AFeature("F-0", "0", "Bug"));
            await subject.Save();

            return subject;
        }

        private static Feature AFeature(string referenceId, string order, string type)
        {
            return new Feature
            {
                ReferenceId = referenceId,
                Name = referenceId,
                Order = order,
                Type = type,
            };
        }

        // An item an upper unit reads is listed by that unit once it holds it, which a refresh would otherwise do.
        private async Task GivenTheUpperUnitHolds(Portfolio upperUnit, Feature item)
            => Assert.That(await new ItemHolderStore(DatabaseContext).TakeIfUnheld(item.Id, upperUnit.Id, CancellationToken.None), Is.True,
                $"Upper unit {upperUnit.Name} could not take {item.ReferenceId}; another unit already holds it.");

        private FeatureRepository CreateSubject()
        {
            return new FeatureRepository(DatabaseContext, FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>());
        }
    }
}
