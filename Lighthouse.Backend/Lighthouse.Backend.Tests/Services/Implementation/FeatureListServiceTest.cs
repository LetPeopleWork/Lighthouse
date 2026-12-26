using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using System.Security.Claims;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;

namespace Lighthouse.Backend.Tests.Services.Implementation
{
    [TestFixture]
    [Category("epic-6400-fast-with-many-features")]
    [Category("slice-04")]
    public class FeatureListServiceTest
    {
        private const int Platform = 1;
        private const int Strategy = 2;
        private const int Atlas = 10;
        private const int Cobalt = 11;
        private const int Orbit = 3;

        private static readonly DateTimeOffset Now = new(2026, 10, 24, 9, 0, 0, TimeSpan.Zero);

        private static readonly int[] OnlyAtlas = [Atlas];

        private static readonly int[] OnlyPlatform = [Platform];

        private static readonly int[] PlatformAndOrbit = [Platform, Orbit];

        private static readonly ItemHeldElsewhere[] OrbitNamedAndTheHiddenHolderNot = [new("NW-3", "Orbit"), new("NW-9", null)];

        private static readonly string[] ParentsOfTheRows = ["ST-1", "ST-2"];

        private static readonly string[] CheckoutThenSearch = ["Checkout redesign", "Search revamp"];

        private static readonly string[] OnlyCheckout = ["NW-1"];

        private static readonly string[] OnlyCheckoutName = ["Checkout redesign"];

        private static readonly int[] PositionsOneAndTwo = [1, 2];

        private static readonly bool[] BothMovable = [true, true];

        private static readonly string[] OnlyTheReadableParent = ["ST-1"];

        private static readonly string[] OnlyTheReadableCopy = ["Readable copy"];

        private readonly ClaimsPrincipal reader = new();

        private Mock<IFeatureListReader> featureListReaderMock = null!;
        private Mock<IRbacAdministrationService> rbacMock = null!;
        private Mock<IWorkOnFeatures> workOnFeaturesMock = null!;
        private Team atlas = null!;
        private Team cobalt = null!;

        [SetUp]
        public void SetUp()
        {
            atlas = new Team { Id = Atlas, Name = "Atlas" };
            cobalt = new Team { Id = Cobalt, Name = "Cobalt" };

            featureListReaderMock = new Mock<IFeatureListReader>();
            featureListReaderMock.Setup(r => r.WholeGraphWithoutHistograms()).Returns(() => []);
            featureListReaderMock.Setup(r => r.ParentsOf(It.IsAny<IReadOnlyCollection<string>>())).Returns([]);
            featureListReaderMock.Setup(r => r.ClaimedButHeldElsewhere(It.IsAny<int>())).Returns(new Dictionary<string, int>());
            rbacMock = new Mock<IRbacAdministrationService>();
            workOnFeaturesMock = new Mock<IWorkOnFeatures>();

            rbacMock.Setup(rbac => rbac.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(OnlyPlatform);
            rbacMock.Setup(rbac => rbac.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(OnlyAtlas);
        }

        [Test]
        public async Task The_rows_come_in_the_order_the_reader_gives_them_carrying_their_position_and_move_verdict()
        {
            var checkout = AFeature(1, "NW-1", "Checkout redesign");
            var search = AFeature(2, "NW-2", "Search revamp");
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([checkout, search]);

            var list = await TheListOfThePlatform();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list.Features.Select(row => row.Name), Is.EqualTo(CheckoutThenSearch));
                Assert.That(list.Features.Select(feature => list.Positions[feature.Id]), Is.EqualTo(PositionsOneAndTwo));
                Assert.That(list.Features.Select(feature => list.Verdicts[feature.Id].CanMove), Is.EqualTo(BothMovable));
            }
        }

        [Test]
        public async Task A_parent_is_named_only_when_the_reader_may_read_a_Portfolio_it_sits_in()
        {
            var checkout = AFeature(1, "NW-1", "Checkout redesign", parentReferenceId: "ST-1");
            var search = AFeature(2, "NW-2", "Search revamp", parentReferenceId: "ST-2");
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([checkout, search]);
            featureListReaderMock
                .Setup(r => r.ParentsOf(It.Is<IReadOnlyCollection<string>>(references => references.OrderBy(reference => reference).SequenceEqual(ParentsOfTheRows))))
                .Returns([
                    new FeatureParent("ST-1", "Platform 2027", "https://tracker.example/ST-1", [Platform]),
                    new FeatureParent("ST-2", "Hidden strategy", "https://tracker.example/ST-2", [Strategy]),
                ]);

            var list = await TheListOfThePlatform();

            Assert.That(list.Parents.Select(parent => parent.ReferenceId), Is.EqualTo(OnlyTheReadableParent));
        }

        [Test]
        public async Task A_Team_the_reader_may_not_read_is_left_out_of_the_work_at_hand_rather_than_refused()
        {
            var checkout = AFeature(1, "NW-1", "Checkout redesign");
            checkout.AddOrUpdateWorkForTeam(atlas, 3, 5);
            checkout.AddOrUpdateWorkForTeam(cobalt, 3, 5);
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([checkout]);
            workOnFeaturesMock.Setup(metrics => metrics.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>()))
                .Returns(["NW-1", null, string.Empty]);

            var list = await TheListOfThePlatform();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list.ActiveWork.Select(work => work.LeafUnitId), Is.EqualTo(OnlyAtlas));
                Assert.That(list.ActiveWork.Single().FeatureReferenceIds, Is.EqualTo(OnlyCheckout));
            }
        }

        [Test]
        public async Task A_Team_s_work_names_only_the_Features_among_the_rows_never_one_of_a_Portfolio_the_reader_cannot_read()
        {
            var checkout = AFeature(1, "NW-1", "Checkout redesign");
            checkout.AddOrUpdateWorkForTeam(atlas, 3, 5);
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([checkout]);
            workOnFeaturesMock.Setup(metrics => metrics.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>()))
                .Returns(["NW-1", "NW-9"]);

            var list = await TheListOfThePlatform();

            Assert.That(list.ActiveWork.Single().FeatureReferenceIds, Is.EqualTo(OnlyCheckout));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task A_parent_held_twice_is_named_once_from_the_copy_the_reader_may_read_whichever_copy_comes_first(bool unreadableCopyFirst)
        {
            var checkout = AFeature(1, "NW-1", "Checkout redesign", parentReferenceId: "ST-1");
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([checkout]);
            var hiddenCopy = new FeatureParent("ST-1", "Hidden copy", "https://tracker.example/hidden", [Strategy]);
            var readableCopy = new FeatureParent("ST-1", "Readable copy", "https://tracker.example/readable", [Platform]);
            featureListReaderMock.Setup(r => r.ParentsOf(It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(unreadableCopyFirst ? [hiddenCopy, readableCopy] : [readableCopy, hiddenCopy]);

            var list = await TheListOfThePlatform();

            Assert.That(list.Parents.Select(parent => parent.Name), Is.EqualTo(OnlyTheReadableCopy));
        }

        [Test]
        public async Task A_parent_held_twice_in_Portfolios_the_reader_may_read_is_named_once()
        {
            var checkout = AFeature(1, "NW-1", "Checkout redesign", parentReferenceId: "ST-1");
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([checkout]);
            featureListReaderMock.Setup(r => r.ParentsOf(It.IsAny<IReadOnlyCollection<string>>())).Returns([
                new FeatureParent("ST-1", "First copy", "https://tracker.example/first", [Platform]),
                new FeatureParent("ST-1", "Second copy", "https://tracker.example/second", [Platform]),
            ]);

            var list = await TheListOfThePlatform();

            Assert.That(list.Parents, Has.Count.EqualTo(1));
        }

        [Test]
        public void The_service_stays_within_seven_constructor_parameters()
        {
            var parameters = typeof(FeatureListService).GetConstructors().Single().GetParameters();

            Assert.That(parameters, Has.Length.LessThanOrEqualTo(7));
        }

        [Test]
        public void The_service_and_its_dependency_rendering_depend_on_the_reader_and_never_on_the_repository()
        {
            var parameterTypes = new[] { typeof(FeatureListService), typeof(FeatureDependencyRendering) }
                .SelectMany(type => type.GetConstructors().Single().GetParameters())
                .Select(parameter => parameter.ParameterType)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parameterTypes, Does.Contain(typeof(IFeatureListReader)));
                Assert.That(parameterTypes, Does.Not.Contain(typeof(IFeatureRepository)));
            }
        }

        [Test]
        public async Task A_Team_s_list_holds_the_Features_the_reader_gives_for_the_Team_read_and_filtered_as_a_Portfolio_s_are()
        {
            var checkout = AFeature(1, "NW-1", "Checkout redesign");
            var hidden = AFeature(2, "NW-2", "Hidden", portfolioId: Strategy);
            featureListReaderMock.Setup(r => r.FeaturesOfLeafUnit(Atlas)).Returns([checkout, hidden]);

            var list = await AService().ForLeafUnitAsync(reader, Atlas, CancellationToken.None);

            Assert.That(list.Features.Select(row => row.Name), Is.EqualTo(OnlyCheckoutName));
        }

        [Test]
        public void A_Team_that_does_not_exist_has_no_list_to_open_while_one_that_does_has()
        {
            var teams = new Mock<IUnitReader>();
            teams.Setup(reader => reader.Exists(UnitId.ForTeam(Atlas))).Returns(true);

            var service = AService(teams.Object);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(service.LeafUnitExists(Atlas), Is.True);
                Assert.That(service.LeafUnitExists(9999), Is.False);
            }
        }

        [Test]
        public async Task A_parent_held_by_several_Portfolios_is_named_when_the_reader_may_read_any_one_of_them()
        {
            var checkout = AFeature(1, "NW-1", "Checkout redesign", parentReferenceId: "ST-1");
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([checkout]);
            featureListReaderMock.Setup(r => r.ParentsOf(It.IsAny<IReadOnlyCollection<string>>())).Returns([
                new FeatureParent("ST-1", "Platform 2027", "https://tracker.example/ST-1", [Strategy, Platform]),
            ]);

            var list = await TheListOfThePlatform();

            Assert.That(list.Parents.Select(parent => parent.ReferenceId), Is.EqualTo(OnlyTheReadableParent));
        }

        [Test]
        public async Task A_Feature_without_a_reference_id_is_never_taken_for_one_a_Team_has_in_progress()
        {
            var unreferenced = AFeature(1, string.Empty, "Not yet in the tracker");
            unreferenced.AddOrUpdateWorkForTeam(atlas, 3, 5);
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([unreferenced]);
            workOnFeaturesMock.Setup(metrics => metrics.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>()))
                .Returns([string.Empty]);

            var list = await TheListOfThePlatform();

            Assert.That(list.ActiveWork.Single().FeatureReferenceIds, Is.Empty);
        }

        [Test]
        public async Task Items_held_elsewhere_come_in_reference_order_and_name_only_a_holder_the_reader_may_read()
        {
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([]);
            featureListReaderMock.Setup(r => r.ClaimedButHeldElsewhere(Platform)).Returns(new Dictionary<string, int> { ["NW-9"] = Strategy, ["NW-3"] = Orbit });
            rbacMock.Setup(rbac => rbac.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(PlatformAndOrbit);
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindUpperUnit(Orbit)).Returns(new Portfolio { Id = Orbit, Name = "Orbit" });
            units.Setup(reader => reader.FindUpperUnit(Strategy)).Returns(new Portfolio { Id = Strategy, Name = "Hidden strategy" });

            var list = await AService(units.Object).ForUpperUnitAsync(reader, Platform, CancellationToken.None);

            Assert.That(list.HeldElsewhere, Is.EqualTo(OrbitNamedAndTheHiddenHolderNot));
        }

        [Test]
        public async Task TheList_AsksWhatALeafUnitHasInProgressOnTheDayOfTheInstance()
        {
            var lateEveningThatIsTomorrowInZurich = new FakeLighthouseClock(
                new DateTimeOffset(2026, 3, 10, 23, 30, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));
            var checkout = AFeature(1, "NW-1", "Checkout redesign");
            checkout.AddOrUpdateWorkForTeam(atlas, 3, 5);
            featureListReaderMock.Setup(r => r.FeaturesOfUpperUnit(Platform)).Returns([checkout]);
            workOnFeaturesMock.Setup(work => work.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>())).Returns([]);

            await AService(instanceClock: lateEveningThatIsTomorrowInZurich).ForUpperUnitAsync(reader, Platform, CancellationToken.None);

            workOnFeaturesMock.Verify(work => work.InProgressReferences(It.IsAny<Team>(), new DateTime(2026, 3, 11, 0, 0, 0, DateTimeKind.Utc)), Times.AtLeastOnce);
        }

        private async Task<FeatureListRead> TheListOfThePlatform()
            => await AService().ForUpperUnitAsync(reader, Platform, CancellationToken.None);

        private FeatureListService AService(IUnitReader? units = null, FakeLighthouseClock? instanceClock = null)
        {
            var clock = instanceClock ?? new FakeLighthouseClock(Now);
            var positions = new Mock<IFeaturePositionMap>();
            positions.Setup(map => map.GetAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<int, int> { [1] = 1, [2] = 2 });

            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) =>
                    requested.ToDictionary(feature => feature.Id, _ => FeatureMoveVerdict.Allowed));

            var decision = new DependencyDecision(new DependencyHonourPolicy(), Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));

            return new FeatureListService(
                featureListReaderMock.Object,
                rbacMock.Object,
                positions.Object,
                moves.Object,
                new FeatureDependencyRendering(featureListReaderMock.Object, rbacMock.Object, decision, new ForecastsArrangedForTheFeatures()),
                new FeatureListActiveWork(workOnFeaturesMock.Object, rbacMock.Object, clock, UnitsOfTheTeams.Of(new[] { atlas, cobalt })),
                new FeatureListOwners(units ?? Mock.Of<IUnitReader>()));
        }

        private static Feature AFeature(int id, string referenceId, string name, string parentReferenceId = "", int portfolioId = Platform)
        {
            var feature = new Feature(new WorkItemBase
            {
                ReferenceId = referenceId,
                Name = name,
                ParentReferenceId = parentReferenceId,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
            })
            {
                Id = id,
            };

            feature.UpperUnits.Add(new Portfolio { Id = portfolioId, Name = "Northwind Platform" });

            return feature;
        }
    }
}
