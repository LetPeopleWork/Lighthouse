using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using System.Text.Json;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.API
{
    public class FeaturesControllerTest
    {
        private readonly List<Feature> parentFeatures = new List<Feature>();
        private readonly List<Feature> features = new List<Feature>();
        private readonly List<WorkItem> workItems = new List<WorkItem>();

        private static int featureCounter = 0;

        private const string TheFeatureThatWaits = "F-WAITING";

        private const string TheBlockerBehindTheWall = "F-HIDDEN";

        private static readonly string[] OnlyPlatform = ["Platform"];

        private static readonly string[] OnlyTheFeatureThatWaits = [TheFeatureThatWaits];

        private Mock<Lighthouse.Backend.Modules.WorkItems.Contracts.IBlockedItemService> blockedItemsMock;
        private Mock<IFeatureRepository> featureRepositoryMock;
        private Mock<IWorkItemRepository> workItemRepositoryMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IRbacAdministrationService> rbacAdministrationServiceMock;
        private Mock<IFeatureRankingService> featureRankingServiceMock;
        private Mock<IFeatureOrderingPolicyProvider> featureOrderingPolicyProviderMock;
        private FeatureMoveVerdict moveVerdict;

        [SetUp]
        public void Setup()
        {
            blockedItemsMock = new Mock<Lighthouse.Backend.Modules.WorkItems.Contracts.IBlockedItemService>();
            featureRepositoryMock = new Mock<IFeatureRepository>();
            workItemRepositoryMock = new Mock<IWorkItemRepository>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            rbacAdministrationServiceMock = new Mock<IRbacAdministrationService>();
            featureRankingServiceMock = new Mock<IFeatureRankingService>();
            featureOrderingPolicyProviderMock = new Mock<IFeatureOrderingPolicyProvider>();
            featureOrderingPolicyProviderMock.Setup(x => x.GetPolicy()).Returns(FeatureOrderingPolicy.ManualOrder);
            moveVerdict = FeatureMoveVerdict.Allowed;

            features.Clear();
            parentFeatures.Clear();
            workItems.Clear();

            // Mirrors FeatureRepository, which orders by FeatureComparer before returning -
            // the controller no longer re-sorts what the repository already sorted.
            featureRepositoryMock.Setup(x => x.GetAll())
                .Returns(() => features.Union(parentFeatures).OrderBy(f => f, new FeatureComparer()).ToList());
            featureRepositoryMock.Setup(x => x.FeaturesWithIds(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns((IReadOnlyCollection<int> ids) => features.Union(parentFeatures).Where(f => ids.Contains(f.Id)).OrderBy(f => f, new FeatureComparer()).ToList());
            featureRepositoryMock.Setup(x => x.FeaturesWithReferenceIds(It.IsAny<IReadOnlyCollection<string>>()))
                .Returns((IReadOnlyCollection<string> references) => features.Union(parentFeatures).Where(f => references.Contains(f.ReferenceId)).OrderBy(f => f, new FeatureComparer()).ToList());

            featureRepositoryMock.Setup(x => x.WholeGraphWithoutHistograms())
                .Returns(() => features.Union(parentFeatures).OrderBy(f => f, new FeatureComparer()).ToList());

            // The same stand-in store the two reads above answer from, so a Feature this fixture holds is
            // one a dependency naming it resolves against.
            featureRepositoryMock.Setup(x => x.GetAllReferenceIds())
                .Returns(() => features.Union(parentFeatures).Select(f => f.ReferenceId).ToList());

            featureRepositoryMock.Setup(x => x.GetById(It.IsAny<int>()))
                .Returns((int id) => features.Union(parentFeatures).SingleOrDefault(f => f.Id == id));

            workItemRepositoryMock.Setup(x => x.ItemsWithParent(It.IsAny<string>()))
                .Returns((string parentReferenceId) => workItems.Where(w => w.ParentReferenceId == parentReferenceId).ToList());

            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
        }

        [Test]
        public void FeaturesController_HasAuthorizeAttribute()
        {
            var attribute = typeof(FeaturesController)
                .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>()
                .SingleOrDefault();

            Assert.That(attribute, Is.Not.Null);
        }

        [Test]
        public async Task GetParentFeatures_FeatureReferenceNotFound_ReturnsEmptyList()
        {
            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsByReference(["1886"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = response.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var result = okResult.Value as List<FeatureDto>;

                Assert.That(result, Is.Empty);
            }
        }

        [Test]
        public async Task GetParentFeatures_FeatureReferenceFound_ReturnsFeatureDto()
        {
            var feature = CreateFeatureByReferenceId("1886");
            parentFeatures.Add(feature);

            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsByReference(["1886"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = response.Result as OkObjectResult;

                Assert.That(okResult.StatusCode, Is.EqualTo(200));
                var result = okResult.Value as List<FeatureDto>;
                Assert.That(result, Has.Count.EqualTo(1));

                Assert.That(result[0].ReferenceId, Is.EqualTo("1886"));
                Assert.That(result[0].Url, Is.EqualTo("https://example.com/feature/1886"));
                Assert.That(result[0].Name, Is.EqualTo("Feature 1886"));
            }
        }

        [Test]
        public async Task GetParentFeatures_FeatureReferenceFoundWithMultipleIds_ReturnsAllMatchingFeatures()
        {
            var feature1 = CreateFeatureByReferenceId("1886");
            var feature2 = CreateFeatureByReferenceId("1887");

            parentFeatures.Add(feature1);
            parentFeatures.Add(feature2);

            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsByReference(["1886", "1887"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = response.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));
                var result = okResult.Value as List<FeatureDto>;
                Assert.That(result, Has.Count.EqualTo(2));

                Assert.That(result[0].ReferenceId, Is.EqualTo("1886"));
                Assert.That(result[0].Url, Is.EqualTo("https://example.com/feature/1886"));
                Assert.That(result[0].Name, Is.EqualTo("Feature 1886"));

                Assert.That(result[1].ReferenceId, Is.EqualTo("1887"));
                Assert.That(result[1].Url, Is.EqualTo("https://example.com/feature/1887"));
                Assert.That(result[1].Name, Is.EqualTo("Feature 1887"));
            }
        }

        [Test]
        public async Task GetParentFeatures_FeaturesFound_ReturnsInCorrectOrder()
        {
            var feature1 = CreateFeatureByReferenceId("1886");
            feature1.Order = "12";

            var feature2 = CreateFeatureByReferenceId("1887");
            feature2.Order = "2";

            parentFeatures.Add(feature1);
            parentFeatures.Add(feature2);

            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsByReference(["1886", "1887"]);

            using (Assert.EnterMultipleScope())
            {
                var okResult = response.Result as OkObjectResult;
                var result = okResult.Value as List<FeatureDto>;

                Assert.That(result[0].ReferenceId, Is.EqualTo("1887"));
                Assert.That(result[1].ReferenceId, Is.EqualTo("1886"));
            }
        }

        [Test]
        public async Task GetFeatureDetails_NoParameter_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsById(new List<int>());

            Assert.That(response.Result, Is.InstanceOf<BadRequestResult>());
        }

        [Test]
        public async Task GetFeatureDetails_SingleId_DoesNotExist_ReturnsEmptyList()
        {
            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsById(new List<int> { 1886 });


            var okResult = response.Result as OkObjectResult;
            var result = okResult.Value as List<FeatureDto>;

            Assert.That(result, Has.Count.EqualTo(0));
        }

        [Test]
        public async Task GetFeatureDetails_SingleId_Exists_ReturnsFeatureDto()
        {
            var feature = CreateFeatureById(1886);
            features.Add(feature);

            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsById(new List<int> { 1886 });

            using (Assert.EnterMultipleScope())
            {
                var okResult = response.Result as OkObjectResult;
                var result = okResult.Value as List<FeatureDto>;

                Assert.That(result, Has.Count.EqualTo(1));

                var featureDto = result[0];
                Assert.That(featureDto.Id, Is.EqualTo(1886));
            }
        }

        [Test]
        public async Task GetFeatureDetails_SingleId_WithUnreadableLinkedPortfolios_SkipsFeature()
        {
            var visiblePortfolio = new Portfolio { Id = 1, Name = "Visible" };
            var hiddenPortfolio = new Portfolio { Id = 2, Name = "Hidden" };

            var visibleFeature = CreateFeatureById(1886);
            visibleFeature.UpperUnits.Add(visiblePortfolio);

            var hiddenFeature = CreateFeatureById(1887);
            hiddenFeature.UpperUnits.Add(hiddenPortfolio);

            features.Add(visibleFeature);
            features.Add(hiddenFeature);

            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([visiblePortfolio.Id]);

            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsById(new List<int> { 1886, 1887 });

            var okResult = response.Result as OkObjectResult;
            var result = okResult!.Value as List<FeatureDto>;

            Assert.That(result!.Select(x => x.Id), Is.EqualTo([1886]));
        }

        [Test]
        public async Task GetFeatureDetails_SingleId_FiltersUnreadableProjectReferences()
        {
            var visiblePortfolio = new Portfolio { Id = 1, Name = "Visible" };
            var hiddenPortfolio = new Portfolio { Id = 2, Name = "Hidden" };

            var feature = CreateFeatureById(1886);
            feature.UpperUnits.Add(visiblePortfolio);
            feature.UpperUnits.Add(hiddenPortfolio);
            features.Add(feature);

            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([visiblePortfolio.Id]);

            var subject = CreateSubject();
            var response = await subject.GetFeatureDetailsById(new List<int> { 1886 });

            var okResult = response.Result as OkObjectResult;
            var result = okResult!.Value as List<FeatureDto>;

            Assert.That(result![0].Projects.Select(x => x.Id), Is.EqualTo(new[] { visiblePortfolio.Id }));
        }

        [Test]
        public async Task GetFeatureDetails_AFeatureIsBlockedWhenOnlyOneOfItsPortfoliosBlocksIt()
        {
            var platform = new Portfolio { Id = 1, Name = "Platform" };
            var strategy = new Portfolio { Id = 2, Name = "Strategy" };
            var feature = CreateFeatureById(1886);
            feature.UpperUnits.Add(platform);
            feature.UpperUnits.Add(strategy);
            features.Add(feature);
            blockedItemsMock.Setup(blocked => blocked.IsBlocked(feature, strategy)).Returns(true);

            var response = await CreateSubject().GetFeatureDetailsById([1886]);

            var result = (response.Result as OkObjectResult)!.Value as List<FeatureDto>;
            Assert.That(result![0].IsBlocked, Is.True);
        }

        [Test]
        public async Task GetFeatureWorkItems_OnlyAnItemOfATeamCanBeBlocked()
        {
            var feature = CreateFeatureById(1886);
            feature.ReferenceId = "FTR-1886";
            features.Add(feature);
            var ofATeam = new WorkItem(new WorkItemBase { ReferenceId = "STORY-1", Name = "Story 1", State = "Doing", StateCategory = StateCategories.Doing }, new Team { Id = 7 }) { Id = 1, ParentReferenceId = "FTR-1886" };
            workItems.Add(ofATeam);
            workItems.Add(CreateWorkItem(2, "FTR-1886", "STORY-2", "Story 2"));
            blockedItemsMock.Setup(blocked => blocked.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>())).Returns(true);

            var response = await CreateSubject().GetFeatureWorkItems(1886);

            var items = ((response.Result as OkObjectResult)!.Value as ItemChildrenDto)!.Items.ToDictionary(item => item.ReferenceId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(items["STORY-1"].IsBlocked, Is.True);
                Assert.That(items["STORY-2"].IsBlocked, Is.False);
            }
        }

        [Test]
        public async Task GetFeatureDetails_ShowsThePlaceOfTheFeatureAndWhatStandsInTheWayOfMovingIt()
        {
            var portfolio = new Portfolio { Id = 1, Name = "Platform" };
            var feature = CreateFeatureById(1886);
            feature.UpperUnits.Add(portfolio);
            features.Add(feature);
            moveVerdict = new FeatureMoveVerdict(false, FeatureMoveVerdict.NoWriteOnEveryPortfolio, [portfolio]);

            var response = await CreateSubject().GetFeatureDetailsById([1886]);

            var result = (response.Result as OkObjectResult)!.Value as List<FeatureDto>;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result![0].BlockingPortfolios.Select(blocking => blocking.Name), Is.EqualTo(OnlyPlatform));
                Assert.That((result[0].Position, result[0].CanMove, result[0].MoveBlockReason), Is.EqualTo(((int?)1, false, FeatureMoveVerdict.NoWriteOnEveryPortfolio)));
            }
        }

        /// <summary>
        /// Deliberate, and deliberately unlike the field beside it. The count of what a Feature waits on is
        /// taken across every Feature this Lighthouse holds, including ones the caller may not open, while
        /// the list of Portfolios standing in the way of a move next to it shows only what the caller may
        /// see. Counting only readable blockers would report nothing at all here, and a Feature that is
        /// waiting would look like a Feature that is free to go - the one thing the number exists to deny.
        /// Saying "waiting on one, and I cannot show you which" tells the truth and leaves the reader
        /// somewhere to go and ask; the blocker's name, its Portfolio and its state never leave the server.
        /// </summary>
        [Test]
        public async Task GetFeatureDetails_BlockerInAnUnreadablePortfolio_IsStillCounted()
        {
            var visiblePortfolio = new Portfolio { Id = 1, Name = "Visible" };
            var hiddenPortfolio = new Portfolio { Id = 2, Name = "Hidden" };

            var blocker = new Feature { Id = 4365, ReferenceId = TheBlockerBehindTheWall, Name = "Rebuild the search index" };
            blocker.UpperUnits.Add(hiddenPortfolio);

            var waiting = new Feature { Id = 4366, ReferenceId = TheFeatureThatWaits, Name = "Publish the partner catalogue" };
            waiting.UpperUnits.Add(visiblePortfolio);
            waiting.ReplaceDependsOnReferences(
                [new FeatureDependencyReference(waiting.Id, TheBlockerBehindTheWall, DependencySource.TrackerLink)]);

            features.Add(waiting);
            features.Add(blocker);

            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([visiblePortfolio.Id]);

            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsById([waiting.Id, blocker.Id]);
            var result = (response.Result as OkObjectResult)!.Value as List<FeatureDto>;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result!.Select(dto => dto.ReferenceId), Is.EqualTo(OnlyTheFeatureThatWaits),
                    "The blocker has to stay out of the payload, or a count that reaches past the wall would not be what this is measuring.");

                Assert.That(result[0].DependsOn, Has.Count.EqualTo(1),
                    "The Feature waits on one thing the caller may not read, and the list has to say so rather than come back short.");
                Assert.That(result[0].DependsOn[0].IsWithheld, Is.True,
                    "A Feature behind a wall is listed as withheld, so the row says something is waited on without naming it.");
                Assert.That(result[0].DependsOn[0].Name, Is.Empty,
                    "A withheld entry names nothing.");
            }
        }

        [Test]
        public async Task GetFeatureDetails_MultipleIds_AllExists_ReturnsFeatureDtos()
        {
            var feature1 = CreateFeatureById(18);
            features.Add(feature1);
            var feature2 = CreateFeatureById(86);
            features.Add(feature2);

            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsById(new List<int> { 18, 86 });

            using (Assert.EnterMultipleScope())
            {
                var okResult = response.Result as OkObjectResult;
                var result = okResult.Value as List<FeatureDto>;

                Assert.That(result, Has.Count.EqualTo(2));

                var featureDto1 = result[0];
                Assert.That(featureDto1.Id, Is.EqualTo(18));

                var featureDto2 = result[1];
                Assert.That(featureDto2.Id, Is.EqualTo(86));
            }
        }

        [Test]
        public async Task GetFeatureDetails_MultipleIds_SomeExist_ReturnsExistingFeatureDtos_SkipsMissing()
        {
            var feature = CreateFeatureById(1886);
            features.Add(feature);

            var subject = CreateSubject();

            var response = await subject.GetFeatureDetailsById(new List<int> { 1886, 1896 });

            using (Assert.EnterMultipleScope())
            {
                var okResult = response.Result as OkObjectResult;
                var result = okResult.Value as List<FeatureDto>;

                Assert.That(result, Has.Count.EqualTo(1));

                var featureDto = result[0];
                Assert.That(featureDto.Id, Is.EqualTo(1886));
            }
        }

        [Test]
        public async Task GetFeatureWorkItems_FeatureDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = await subject.GetFeatureWorkItems(99);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task GetFeatureWorkItems_FeatureExists_ReturnsChildWorkItems()
        {
            var feature = CreateFeatureById(1886);
            feature.ReferenceId = "FTR-1886";
            features.Add(feature);

            workItems.Add(CreateWorkItem(1, "FTR-1886", "STORY-1", "Story 1"));
            workItems.Add(CreateWorkItem(2, "FTR-1886", "STORY-2", "Story 2"));
            workItems.Add(CreateWorkItem(3, "FTR-1000", "STORY-3", "Story 3"));

            var expectedStories = new[] { "STORY-1", "STORY-2" };

            var response = await CreateSubject().GetFeatureWorkItems(1886);

            var children = (response.Result as OkObjectResult)!.Value as ItemChildrenDto;
            Assert.That(children!.Items.Select(item => item.ReferenceId), Is.EquivalentTo(expectedStories));
        }

        [Test]
        public async Task GetFeatureWorkItems_AChildThatIsAFeature_IsNeverShownAsBlocked()
        {
            var parent = CreateFeatureById(1886);
            var child = CreateFeatureById(1887);
            child.ParentReferenceId = parent.ReferenceId;
            features.AddRange([parent, child]);

            var response = await CreateSubject().GetFeatureWorkItems(1886);

            var children = (response.Result as OkObjectResult)!.Value as ItemChildrenDto;
            Assert.That(children!.Items.Select(item => (item.Id, item.IsBlocked)), Is.EqualTo(new[] { (1887, false) }));
        }

        [Test]
        public async Task GetFeatureWorkItems_EveryChildOfAnItemInNoUnitIsClosedToTheReader_CountsThemAndListsNoWorkItems()
        {
            var parent = CreateFeatureById(1886);
            var closed = AFeatureInPortfolio(1887, 7);
            closed.ParentReferenceId = parent.ReferenceId;
            features.AddRange([parent, closed]);
            workItems.Add(CreateWorkItem(1, parent.ReferenceId, "STORY-1", "Story 1"));
            TheCallerCannotRead(7);

            var response = await CreateSubject().GetFeatureWorkItems(1886);

            var children = (response.Result as OkObjectResult)!.Value as ItemChildrenDto;
            Assert.That((children!.Items.Count, children.HiddenCount), Is.EqualTo((0, 1)));
        }

        [Test]
        public async Task GetFeatureWorkItems_WhenFeatureHasNoReadablePortfolio_ReturnsNotFound()
        {
            var hiddenPortfolio = new Portfolio { Id = 2, Name = "Hidden" };
            var feature = CreateFeatureById(1886);
            feature.ReferenceId = "FTR-1886";
            feature.UpperUnits.Add(hiddenPortfolio);
            features.Add(feature);

            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<int>());

            var subject = CreateSubject();
            var response = await subject.GetFeatureWorkItems(1886);

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task MoveFeature_MovedFeatureIsInAPortfolioTheCallerCannotRead_AnswersNotFoundWithoutPlacing()
        {
            const int hiddenPortfolioId = 7;
            var moved = AFeatureInPortfolio(101, hiddenPortfolioId);
            var target = AFeatureInPortfolio(102, 1);
            features.AddRange([moved, target]);
            TheCallerCannotRead(hiddenPortfolioId);

            var response = await CreateSubject().MoveFeature(moved.Id, MoveCommandNaming(target.Id));

            Assert.That(response, Is.InstanceOf<NotFoundResult>());
            featureRankingServiceMock.Verify(
                x => x.PlaceAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Test]
        public async Task MoveFeature_TargetIsInAPortfolioTheCallerCannotRead_AnswersNotFoundWithoutPlacing()
        {
            const int hiddenPortfolioId = 7;
            var moved = AFeatureInPortfolio(101, 1);
            var target = AFeatureInPortfolio(102, hiddenPortfolioId);
            features.AddRange([moved, target]);
            TheCallerCannotRead(hiddenPortfolioId);

            var response = await CreateSubject().MoveFeature(moved.Id, MoveCommandNaming(target.Id));

            Assert.That(response, Is.InstanceOf<NotFoundResult>());
            featureRankingServiceMock.Verify(
                x => x.PlaceAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Test]
        public async Task MoveFeature_TargetIsUnknown_LeavesTheAnswerToTheRankingService()
        {
            const int unknownTargetId = 987654;
            var moved = AFeatureInPortfolio(101, 1);
            features.Add(moved);
            featureRankingServiceMock
                .Setup(x => x.PlaceAsync(moved.Id, unknownTargetId, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(FeatureMovePlacement.TargetNotFound);

            var response = await CreateSubject().MoveFeature(moved.Id, MoveCommandNaming(unknownTargetId));

            Assert.That(response, Is.InstanceOf<NotFoundResult>());
            featureRankingServiceMock.Verify(
                x => x.PlaceAsync(moved.Id, unknownTargetId, true, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task MoveFeature_CallerMayNotMoveTheFeature_NeverLooksAtTheTarget()
        {
            const int hiddenPortfolioId = 7;
            var moved = AFeatureInPortfolio(101, 1);
            var target = AFeatureInPortfolio(102, hiddenPortfolioId);
            features.AddRange([moved, target]);
            TheCallerCannotRead(hiddenPortfolioId);
            moveVerdict = new FeatureMoveVerdict(false, FeatureMoveVerdict.NoWriteOnEveryPortfolio, []);

            var response = await CreateSubject().MoveFeature(moved.Id, MoveCommandNaming(target.Id));

            Assert.That(response, Is.InstanceOf<ForbidResult>());
            featureRepositoryMock.Verify(x => x.GetById(target.Id), Times.Never);
        }

        [Test]
        public async Task MoveFeature_ToTheBottomWithNoTarget_PlacesTheFeatureWithoutLookingUpATarget()
        {
            var moved = AFeatureInPortfolio(101, 1);
            features.Add(moved);
            featureRankingServiceMock
                .Setup(x => x.PlaceAsync(moved.Id, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(FeatureMovePlacement.Placed);

            var response = await CreateSubject().MoveFeature(moved.Id, JsonElement.Parse("{\"beforeFeatureId\":null}"));

            Assert.That(response, Is.InstanceOf<OkResult>());
            featureRankingServiceMock.Verify(x => x.PlaceAsync(moved.Id, null, true, It.IsAny<CancellationToken>()), Times.Once);
            featureRepositoryMock.Verify(x => x.GetById(moved.Id), Times.Once);
            featureRepositoryMock.Verify(x => x.GetById(It.Is<int>(id => id != moved.Id)), Times.Never);
        }

        private void TheCallerCannotRead(int portfolioId)
        {
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().Where(id => id != portfolioId).ToArray());
        }

        private Feature AFeatureInPortfolio(int featureId, int portfolioId)
        {
            var feature = CreateFeatureById(featureId);
            feature.UpperUnits.Add(new Portfolio { Id = portfolioId, Name = $"Portfolio {portfolioId}" });

            return feature;
        }

        /// <summary>
        /// The list of every Feature is read without its forecast rows, which Forecasting answers instead. A blocker
        /// that still has work and has a stored completion forecast can be forecast, so the dependency on it is
        /// honoured; judging it from the rows the list does not carry would call every unfinished blocker
        /// unforecastable.
        /// </summary>
        [Test]
        public async Task GetAllFeatures_ABlockerWithAStoredCompletionForecast_IsNotJudgedUnforecastable()
        {
            var portfolio = new Portfolio { Id = 1, Name = "Catalogue" };
            var team = new Team { Id = 3, Name = "Search" };

            var blocker = new Feature([(team, 4, 6)]) { Id = 4365, ReferenceId = "F-BLOCKER", Name = "Rebuild the search index" };
            blocker.UpperUnits.Add(portfolio);

            var waiting = new Feature { Id = 4366, ReferenceId = TheFeatureThatWaits, Name = "Publish the partner catalogue" };
            waiting.UpperUnits.Add(portfolio);
            waiting.ReplaceDependsOnReferences(
                [new FeatureDependencyReference(waiting.Id, blocker.ReferenceId, DependencySource.TrackerLink)]);

            features.Add(waiting);
            features.Add(blocker);

            var storedForecast = new ItemForecast(
                blocker.Id,
                [new WhenForecast(new Dictionary<int, int> { { 10, 100 } }) { TeamId = team.Id, HasSufficientData = true }],
                []);
            var forecasting = new Mock<IItemForecastReader>();
            forecasting
                .Setup(reader => reader.ForecastsOf(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<ForecastParts>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids, ForecastParts _) => ids.ToDictionary(
                    id => id,
                    id => id == blocker.Id ? storedForecast : ItemForecast.None(id)));

            var subject = CreateSubject(forecasting.Object);

            var response = await subject.GetAllFeatures();
            var result = (response.Result as OkObjectResult)!.Value as List<FeatureDto>;
            var waitingRow = result!.Single(dto => dto.ReferenceId == TheFeatureThatWaits);

            Assert.That(waitingRow.DependsOn.Single().NotHonouredReason, Is.Null,
                "The blocker still has work and a stored completion forecast, so it can be forecast and the dependency on it is honoured.");
        }

        private static JsonElement MoveCommandNaming(int targetFeatureId)
            => JsonElement.Parse($"{{\"beforeFeatureId\":{targetFeatureId}}}");

        private Feature CreateFeatureByReferenceId(string referenceId)
        {
            var feature = new Feature
            {
                Id = featureCounter++,
                ReferenceId = referenceId,
                Url = $"https://example.com/feature/{referenceId}",
                Name = $"Feature {referenceId}",
            };

            return feature;
        }

        private Feature CreateFeatureById(int id)
        {
            var feature = new Feature
            {
                Id = id++,
                ReferenceId = $"{featureCounter++}",
                Url = $"https://example.com/feature/{id}",
                Name = $"Feature {id}",
            };

            return feature;
        }

        private WorkItem CreateWorkItem(int id, string parentReferenceId, string referenceId, string name)
        {
            return new WorkItem
            {
                Id = id,
                ParentReferenceId = parentReferenceId,
                ReferenceId = referenceId,
                Name = name,
                Type = "Story",
                State = "Doing",
                StateCategory = StateCategories.Doing,
            };
        }

        [Test]
        public async Task An_item_above_the_Teams_read_singly_names_the_unit_below_that_the_reader_may_open_and_not_the_one_they_may_not()
        {
            const int openUnit = 201;
            const int closedUnit = 202;
            var holder = new Portfolio { Id = 400, Name = "Strategy" };
            holder.PlaceOnUpperLevel(LevelId.FromNumber(4));
            var initiative = CreateFeatureById(900);
            initiative.UpperUnits.Add(holder);
            features.Add(initiative);
            var outlooks = new Mock<IUpperItemOutlookReader>();
            outlooks
                .Setup(reader => reader.OutlookOfEach(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync(new Dictionary<int, UpperItemOutlook>
                {
                    [initiative.Id] = new UpperItemOutlook(CompletionOutlook.NothingLeft, null, 3, 1, 0, [])
                    {
                        UnitsBelow = [new ItemsHeldByUnit(openUnit, "Northwind", 2, 2, 1), new ItemsHeldByUnit(closedUnit, "Contoso", 2, 1, 0)],
                    },
                });
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().Where(id => id != closedUnit).ToArray());

            var response = await CreateSubject(new ForecastsArrangedForTheFeatures(), outlooks.Object).GetFeatureDetailsById([initiative.Id]);

            var read = ((List<FeatureDto>)((OkObjectResult)response.Result!).Value!).Single();
            Assert.That(read.UnitsBelow.Select(unit => unit.Id), Is.EqualTo(new[] { openUnit }), "A unit the reader may not open is not named on an item read singly, and its items still count in the progress.");
            rbacAdministrationServiceMock.Verify(
                x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()),
                Times.Exactly(2),
                "One question covers every unit the rows show; the other is about the units of everything the items could wait on.");
        }

        [Test]
        public async Task An_item_held_on_two_levels_names_the_one_with_the_lower_place_whatever_its_id()
        {
            var item = CreateFeatureById(901);
            foreach (var level in new[] { 3, 4 })
            {
                var holder = new Portfolio { Id = 400 + level, Name = $"Holder on {level}" };
                holder.PlaceOnUpperLevel(LevelId.FromNumber(level));
                item.UpperUnits.Add(holder);
            }

            features.Add(item);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
            var levelFourWasAddedBelowLevelThree = Mock.Of<IOrganisationStructureQuery>(query =>
                query.Structure(It.IsAny<CancellationToken>()) == Task.FromResult<StructureRead>(new StructureRead.Migrated(new OrganisationStructureView(new[]
                {
                    new LevelView(LevelId.FromNumber(1), 1, "Squad", "Squads", "Task", "Tasks"),
                    new LevelView(LevelId.FromNumber(4), 2, "Train", "Trains", "Epic", "Epics"),
                    new LevelView(LevelId.FromNumber(3), 3, "Program", "Programs", "Theme", "Themes"),
                }))));

            var response = await CreateSubject(new ForecastsArrangedForTheFeatures(), structureQuery: levelFourWasAddedBelowLevelThree).GetAllFeatures();

            var read = ((List<FeatureDto>)((OkObjectResult)response.Result!).Value!).Single(row => row.Id == item.Id);
            Assert.That(read.Level, Is.EqualTo(4));
        }

        private FeaturesController CreateSubject() => CreateSubject(new ForecastsArrangedForTheFeatures());

        private FeaturesController CreateSubject(IItemForecastReader itemForecasts, IUpperItemOutlookReader? upperItemOutlooks = null, IOrganisationStructureQuery? structureQuery = null)
        {
            var featurePositionMapMock = new Mock<IFeaturePositionMap>();
            featurePositionMapMock
                .Setup(x => x.GetAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => features.Union(parentFeatures)
                    .Select((feature, index) => (feature.Id, Position: index + 1))
                    .ToDictionary(entry => entry.Id, entry => entry.Position));

            // These tests are about the read paths, so the move surface answers "may move" for everything.
            // Deciding here who may move what would make every row's authorization this fixture's opinion
            // rather than the real rule's; that rule is judged where it lives, against the real service.
            var featureMoveAuthorizationMock = new Mock<IFeatureMoveAuthorization>();
            featureMoveAuthorizationMock
                .Setup(x => x.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) =>
                    requested.ToDictionary(feature => feature.Id, _ => moveVerdict));

            return new FeaturesController(featureRepositoryMock.Object, workItemRepositoryMock.Object, blackoutPeriodServiceMock.Object, rbacAdministrationServiceMock.Object, blockedItemsMock.Object, featurePositionMapMock.Object, featureMoveAuthorizationMock.Object, featureRankingServiceMock.Object, featureOrderingPolicyProviderMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(DateTimeOffset.UtcNow), new Lighthouse.Backend.Modules.WorkItems.Application.Dependencies.DependencyDecision(new Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies.DependencyHonourPolicy(), Mock.Of<Lighthouse.Backend.Modules.Licensing.Contracts.ILicenseService>(licence => licence.CanUsePremiumFeatures())), itemForecasts, UnitsOfTheTeams.Of([]), TestDoubles.ConnectionsOfTheUnitsRead.Of(), upperItemOutlooks ?? Mock.Of<IUpperItemOutlookReader>(), structureQuery ?? Mock.Of<IOrganisationStructureQuery>(), new FeaturesHeldInMemory(() => features.Union(parentFeatures)), new UnitsOpenToReaderLookup(rbacAdministrationServiceMock.Object, UnitsOfTheTeams.Of([])));
        }
    }
}
