using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.DeliverySources
{
    /// <summary>
    /// A person opens the Release picker of a unit and looks at what a Release would bring along. The scenarios drive the
    /// Delivery source routes over the in-process harness with no web host and the real source resolver; the tracker is the
    /// only double and offers one Release source. Who may ask and under which version prefix is asserted on the wire.
    /// </summary>
    [TestFixture]
    public class DeliverySourcePreviewAtThePortTest
    {
        private const string ReleaseSource = "jira-release";

        private const string TheBoundRelease = "10007";

        private const string TheTrackedItem = "LGH-1";

        private const string AKeyNobodyOffers = "release-train";

        private static readonly string[] OnlyTheReleaseSource = [ReleaseSource];

        private static readonly string[] BothReleases = ["10004", "10005"];

        private static readonly string[] OnlyTheTrackedItem = [TheTrackedItem];

        private static readonly DateTime TheReleaseDate = new(2026, 8, 22, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DeliverySourceProject TheJiraProject = new("LGH", "Lighthouse");

        private static readonly DeliverySourceOption[] ADatedAndAnUndatedRelease =
        [
            new DeliverySourceOption("10004", "Release 1.0", TheReleaseDate, TheJiraProject, false, false, null),
            new DeliverySourceOption("10005", "Release 2.0", null, TheJiraProject, false, false, SourceOptionBlockReason.NoDateSet),
        ];

        private static readonly TestCaseData[] ConnectionsThatDoNotOfferTheAskedSource =
        [
            new TestCaseData(new[] { new DeliverySourceDescriptor(ReleaseSource, "Jira releases") }, AKeyNobodyOffers).SetName("{m}(a key nobody offers)"),
            new TestCaseData(Array.Empty<DeliverySourceDescriptor>(), ReleaseSource).SetName("{m}(a connection that offers no source at all)"),
        ];

        private readonly Mock<ILicenseService> licence = new();

        private ServicePortHarness harness = null!;

        private Mock<IDeliverySourceProvider> theTracker = null!;

        private DeliverySourceDescriptor[] offered = [];

        private IWorkTrackingConnectorFactory? theConnectors;

        private int theUnit;

        [SetUp]
        public async Task GiveTheScenarioItsOwnInstallation()
        {
            licence.Reset();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            offered = [new DeliverySourceDescriptor(ReleaseSource, "Jira releases")];
            theConnectors = null;

            harness = new ServicePortHarness(services => DeliveryRoutesAtThePort.Register(services, licence, TheTracker));
            theUnit = await GivenAUnitTrackingOneItem();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task The_Release_picker_lists_the_source_shows_both_Releases_and_previews_the_Release_with_the_work_coming_along()
        {
            var sources = Value<List<DeliverySourceDto>>(WhenTheSourcesAreListed());
            var options = Value<List<DeliverySourceOptionDto>>(await WhenThePickerIsOpened(ReleaseSource));
            var preview = Value<DeliverySourcePreviewDto>(await WhenThePreviewIsAskedFor(ReleaseSource));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sources.Select(source => source.Key), Is.EqualTo(OnlyTheReleaseSource), "WHAT: the unit is offered other sources than the one its connection offers. WHY: the picker lists what the connection says it can read. HOW: answer the connection's sources.");
                Assert.That(options.Select(option => option.Id), Is.EqualTo(BothReleases));
                Assert.That(options.Single(option => option.Id == "10005").IsSelectable, Is.False, "WHAT: the undated Release can be picked. WHY: a Release without a date has no date to bind. HOW: grey it out with the reason it carries.");
                Assert.That(preview.Name, Is.EqualTo("Release 3.0"));
                Assert.That(preview.Date, Is.EqualTo(TheReleaseDate));
                Assert.That(preview.Features.Select(feature => feature.ReferenceId), Is.EqualTo(OnlyTheTrackedItem), "WHAT: the preview shows other work than what the unit tracks of the Release. WHY: the preview narrows the Release to the unit's own items. HOW: keep only the items the unit holds.");
                Assert.That(preview.EmptyBecause, Is.EqualTo(DeliverySourcePreviewEmptyReason.None));
            }
        }

        [TestCaseSource(nameof(ConnectionsThatDoNotOfferTheAskedSource))]
        public async Task A_source_the_connection_does_not_offer_is_not_found_and_the_tracker_is_never_asked_to_go_and_look(DeliverySourceDescriptor[] whatTheConnectionOffers, string theAskedSource)
        {
            offered = whatTheConnectionOffers;

            var options = await WhenThePickerIsOpened(theAskedSource);
            var preview = await WhenThePreviewIsAskedFor(theAskedSource);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(options, Is.InstanceOf<NotFoundObjectResult>(), $"WHAT: the picker for a source nobody offers was answered {options}. WHY: a source the connection does not offer is not found. HOW: refuse before asking the tracker.");
                Assert.That(preview, Is.InstanceOf<NotFoundObjectResult>(), $"WHAT: the preview for a source nobody offers was answered {preview}. WHY: a source the connection does not offer is not found. HOW: refuse before asking the tracker.");
                theTracker.Verify(provider => provider.GetOptions(It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<string>()), Times.Never);
                theTracker.Verify(provider => provider.ResolveMany(It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<DeliverySourceSweepPurpose>()), Times.Never);
            }
        }

        // --- Given ---

        private IWorkTrackingConnectorFactory TheTracker()
            => theConnectors ??= DeliveryRoutesAtThePort.ConnectorsOffering(
                ReleaseSource,
                "Jira releases",
                _ => new DeliverySourceSnapshot("Release 3.0", TheReleaseDate, [TheTrackedItem]),
                provider =>
                {
                    theTracker = provider;
                    provider.Setup(tracker => tracker.AvailableSources(It.IsAny<WorkTrackingSystemConnection>())).Returns(() => offered);
                    provider.Setup(tracker => tracker.GetOptions(It.IsAny<WorkTrackingSystemConnection>(), ReleaseSource)).ReturnsAsync(ADatedAndAnUndatedRelease);
                });

        private async Task<int> GivenAUnitTrackingOneItem()
        {
            using (var installing = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(installing.ServiceProvider, new DateOnly(2026, 12, 1));
            }

            using var scope = harness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = context.Portfolios.Single(candidate => candidate.Name == "Checkout");
            var item = new Feature(new WorkItemBase
            {
                ReferenceId = TheTrackedItem,
                Name = "Ship the thing",
                Type = "Epic",
                ParentReferenceId = string.Empty,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = TheTrackedItem,
            }, []);
            item.UpperUnits.Add(unit);
            context.Features.Add(item);
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            return unit.Id;
        }

        // --- When ---

        private IActionResult WhenTheSourcesAreListed()
        {
            using var scope = harness.NewScope();
            return TheRoutes(scope.ServiceProvider).GetDeliverySources(theUnit);
        }

        private async Task<IActionResult> WhenThePickerIsOpened(string source)
        {
            using var scope = harness.NewScope();
            return await TheRoutes(scope.ServiceProvider).GetOptions(theUnit, source);
        }

        private async Task<IActionResult> WhenThePreviewIsAskedFor(string source)
        {
            using var scope = harness.NewScope();
            return await TheRoutes(scope.ServiceProvider).Preview(theUnit, source, new PreviewDeliverySourceRequest { SourceReference = TheBoundRelease });
        }

        // --- Then ---

        private static T Value<T>(IActionResult answer)
        {
            Assert.That(answer, Is.InstanceOf<OkObjectResult>(), $"WHAT: a Delivery source route answered {answer} ({(answer as ObjectResult)?.Value}). WHY: a licensed writer of the unit reads its sources. HOW: answer ok.");
            return (T)((OkObjectResult)answer).Value!;
        }

        private static DeliverySourcesController TheRoutes(IServiceProvider services) => DeliveryRoutesAtThePort.BuiltAsTheHostBuildsIt<DeliverySourcesController>(services);
    }
}
