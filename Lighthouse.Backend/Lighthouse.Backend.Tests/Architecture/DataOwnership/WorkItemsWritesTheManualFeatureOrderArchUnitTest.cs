using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Work Items alone writes the manual Feature order. Organisation set-up keeps the rules (where a moved Feature goes, in what
    /// sequence a seed numbers) and asks Work Items to write; it writes no Feature row itself. The rule row reads the compiled code
    /// with the same scanner the owner-only-write rule uses. The behaviour rows drive the two public services on the in-process
    /// database with no host: a move writes only the places that change, a write refused halfway leaves every place as it was,
    /// a seed keeps a place somebody chose while it worked, and every type that opens a transaction on the database context takes
    /// its retry strategy first (Postgres refuses a transaction opened outside it). The retry rule has a ceiling: a transaction
    /// opened on a bare connection is not seen.
    /// </summary>
    [TestFixture]
    public class WorkItemsWritesTheManualFeatureOrderArchUnitTest
    {
        private const int NoSuchFeature = 987654;

        private const string OrganisationSetupNamespace = "Lighthouse.Backend.Modules.OrganisationSetup.";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private ServicePortHarness harness = null!;

        private RecordingDispatcher announcements = null!;

        private int secondFeatureId;

        [TearDown]
        public void DisposeTheDatabase() => harness?.Dispose();

        [Test]
        public void OrganisationSetupWritesNoFeatureRow()
        {
            var writes = OwnerOnlyWriteRule.WritesOfAnotherContextsTables(ProductionModule.Value, TheOwnersOfTheRealTables.ByEntity(), WriterRoots.OfTheProduct)
                .Where(write => write.Writer.StartsWith(OrganisationSetupNamespace, StringComparison.Ordinal) && write.Table == nameof(Feature))
                .Select(write => write.Label)
                .ToList();

            Assert.That(
                writes,
                Is.Empty,
                $"WHAT: Organisation set-up still writes Feature rows itself: {string.Join(", ", writes)}. WHY: the manual order is Work Items' table, and a second writer splits the one place that keeps a move in one transaction with the Postgres retry. HOW: ask the Work Items port to write the places and keep only the placement and sequence rules in set-up.");
        }

        [Test]
        public void EveryTypeThatOpensATransactionOnTheDatabaseContext_AlsoTakesTheRetryStrategy()
        {
            var opening = TypesThatOpenATransactionOnTheDatabaseContext();
            Assert.That(opening, Is.Not.Empty, "WHAT: the scan found no type that opens a transaction on the database context. WHY: the product has several, so the scan reads nothing and the rule below proves nothing. HOW: match the call the code really makes.");

            var taking = TypesThatTakeTheRetryStrategy();
            var withoutStrategy = opening
                .Where(type => !taking.Contains(type))
                .Order(StringComparer.Ordinal)
                .ToList();

            Assert.That(
                withoutStrategy,
                Is.Empty,
                $"WHAT: these types open a transaction on the database context without taking the retry strategy: {string.Join(", ", withoutStrategy)}. WHY: Postgres runs with a retrying strategy that refuses a transaction opened outside it, so the first request that reaches it fails. HOW: hand the whole unit of work to the context's execution strategy.");
        }

        [Test]
        public async Task AMoveWritesOnlyTheFeaturesWhosePlaceChanges()
        {
            var features = await GivenFourFeaturesPlacedOneToFour();

            var seen = await WhenTheSecondFeatureIsPlacedBeforeTheFirst(features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(seen.Placement, Is.EqualTo(FeatureMovePlacement.Placed), "WHAT: the move was not reported as placed. WHY: the caller shows the new order only for a placed move. HOW: report Placed once the places are stored.");
                Assert.That(
                    seen.Writes.StatementsThatWrote,
                    Has.Count.EqualTo(2),
                    $"WHAT: the move sent {seen.Writes.StatementsThatWrote.Count} writing statements for the 2 Features whose place changed. WHY: every needless write is a lock and a row a concurrent move can collide with. HOW: skip the Features that already hold their place.");
                Assert.That(ThePlacesNow(), Is.EqualTo(new[] { ("Second", 1), ("First", 2), ("Third", 3), ("Fourth", 4) }).AsCollection, "WHAT: the places after the move are wrong. WHY: the move is the user's chosen order. HOW: store the whole new sequence.");
                Assert.That(announcements.RankChanges, Is.EqualTo(new[] { features["Second"] }).AsCollection, "WHAT: the rank-changed announcement is not made exactly once for the moved Feature. WHY: the forecast reacts to it. HOW: announce a placed move once, after the commit.");
            }
        }

        [Test]
        public async Task AWriteRefusedHalfwayThroughAMoveLeavesEveryPlaceAsItWas()
        {
            var features = await GivenThreeFeaturesPlacedOneToThree();
            GivenTheDatabaseRefusesTheNewPlaceOfTheFirstFeature();

            var failure = await WhenTheThirdFeatureIsPlacedBeforeTheFirstAndTheDatabaseRefuses(features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failure?.Message, Does.Contain("refused"), "WHAT: the move did not fail with the database's refusal (it was swallowed or failed otherwise). WHY: the caller must learn the move did not happen, and why. HOW: let the database's failure out.");
                Assert.That(ThePlacesNow(), Is.EqualTo(new[] { ("First", 1), ("Second", 2), ("Third", 3) }).AsCollection, "WHAT: a place changed although the move failed. WHY: half a move is an order nobody chose. HOW: write all places in one transaction and roll it back on failure.");
                Assert.That(announcements.RankChanges, Is.Empty, "WHAT: a failed move was announced. WHY: a forecast would run for an order nobody chose. HOW: announce only after the commit.");
            }
        }

        [Test]
        public async Task ASeedKeepsAPlaceSomebodyChoseWhileItWorked()
        {
            var features = await GivenThreeFeaturesTheTrackerRankedAndNobodyPlaced();

            await WhenTheSeedRunsWhileSomebodyPlacesTheSecondFeatureAtSeven(features);

            Assert.That(
                ThePlacesNow(),
                Is.EqualTo(new[] { ("Second", 7), ("First", 8), ("Third", 9) }).AsCollection,
                "WHAT: the seed overwrote a place chosen while it worked, or numbered the others from the wrong end. WHY: a chosen place is never taken back and a seed only fills what is empty. HOW: write only the Features still without a place, after the highest place.");
        }

        [Test]
        public async Task AMoveOfAFeatureThatDoesNotExistIsRefusedAndChangesNothing()
        {
            var features = await GivenTwoFeaturesPlacedOneAndTwo();

            var placement = await WhenAMoveIsAsked(NoSuchFeature, features["First"]);

            ThenTheMoveWasRefusedAs(placement, FeatureMovePlacement.FeatureNotFound);
        }

        [Test]
        public async Task AMoveAgainstATargetThatDoesNotExistIsRefusedAndChangesNothing()
        {
            var features = await GivenTwoFeaturesPlacedOneAndTwo();

            var placement = await WhenAMoveIsAsked(features["Second"], NoSuchFeature);

            ThenTheMoveWasRefusedAs(placement, FeatureMovePlacement.TargetNotFound);
        }

        private async Task<Dictionary<string, int>> GivenTwoFeaturesPlacedOneAndTwo()
            => await GivenFeaturesPlaced(("First", 1), ("Second", 2));

        private async Task<FeatureMovePlacement> WhenAMoveIsAsked(int featureId, int targetFeatureId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IFeatureRankingService>().PlaceAsync(featureId, targetFeatureId, placeBefore: true);
        }

        private void ThenTheMoveWasRefusedAs(FeatureMovePlacement placement, FeatureMovePlacement expected)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(placement, Is.EqualTo(expected), "WHAT: the refusal was not reported as asked. WHY: a move nobody can make must never be answered as done. HOW: report which of the two was not found.");
                Assert.That(ThePlacesNow(), Is.EqualTo(new[] { ("First", 1), ("Second", 2) }).AsCollection, "WHAT: a refused move changed a place. WHY: a refusal must leave the order as it was. HOW: write nothing when a Feature or target is missing.");
                Assert.That(announcements.RankChanges, Is.Empty, "WHAT: a refused move was announced. WHY: a forecast would run for an order nobody chose. HOW: announce only a placed move.");
            }
        }

        private async Task<Dictionary<string, int>> GivenFourFeaturesPlacedOneToFour()
            => await GivenFeaturesPlaced(("First", 1), ("Second", 2), ("Third", 3), ("Fourth", 4));

        private async Task<Dictionary<string, int>> GivenThreeFeaturesPlacedOneToThree()
            => await GivenFeaturesPlaced(("First", 1), ("Second", 2), ("Third", 3));

        private async Task<Dictionary<string, int>> GivenThreeFeaturesTheTrackerRankedAndNobodyPlaced()
            => await GivenFeaturesPlacedWithSomebodyActing(PlaceTheSecondFeatureAtSeven, ("First", null), ("Second", null), ("Third", null));

        private async Task<Dictionary<string, int>> GivenFeaturesPlaced(params (string Name, int? Place)[] features)
            => await GivenFeaturesPlacedWithSomebodyActing(null, features);

        private async Task<Dictionary<string, int>> GivenFeaturesPlacedWithSomebodyActing(Action? whenTheSeedAsksForTheTrackersSequence, params (string Name, int? Place)[] features)
        {
            announcements = new RecordingDispatcher();
            harness = new ServicePortHarness(services => RegisterTheTwoContexts(services, whenTheSeedAsksForTheTrackersSequence));

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var rows = features.Select((feature, index) => new Feature { ReferenceId = $"F{index}", Name = feature.Name, Order = $"{(index + 1) * 10}", ManualRank = feature.Place }).ToList();
            context.Features.AddRange(rows);
            await context.SaveChangesAsync();

            return rows.ToDictionary(row => row.Name, row => row.Id);
        }

        private void RegisterTheTwoContexts(IServiceCollection services, Action? whenTheSeedAsksForTheTrackersSequence)
        {
            services.AddOrganisationSetup();
            services.AddWorkItems();
            services.AddSingleton<IDomainEventDispatcher>(announcements);
            services.AddScoped<IFeatureOrderingPolicyProvider, ThisInstanceOwnsTheOrder>();

            if (whenTheSeedAsksForTheTrackersSequence is not null)
            {
                services.AddScoped<IFeatureOrdering>(provider => new SomebodyActsWhenTheSeedAsksForTheTrackersSequence(
                    new FeatureOrdering(provider.GetRequiredService<IFeatureOrderingPolicyProvider>()),
                    whenTheSeedAsksForTheTrackersSequence));
            }
        }

        private async Task<(FeatureMovePlacement Placement, WritesSeen Writes)> WhenTheSecondFeatureIsPlacedBeforeTheFirst(Dictionary<string, int> features)
        {
            using var scope = harness.NewScope();
            var service = scope.ServiceProvider.GetRequiredService<IFeatureRankingService>();
            var placement = FeatureMovePlacement.FeatureNotFound;

            var writes = await harness.Writes.DuringAsync(async () => placement = await service.PlaceAsync(features["Second"], features["First"], placeBefore: true));

            return (placement, writes);
        }

        private async Task<Exception?> WhenTheThirdFeatureIsPlacedBeforeTheFirstAndTheDatabaseRefuses(Dictionary<string, int> features)
        {
            using var scope = harness.NewScope();
            var service = scope.ServiceProvider.GetRequiredService<IFeatureRankingService>();

            try
            {
                await service.PlaceAsync(features["Third"], features["First"], placeBefore: true);
                return null;
            }
            catch (Exception failure)
            {
                return failure;
            }
        }

        private async Task WhenTheSeedRunsWhileSomebodyPlacesTheSecondFeatureAtSeven(Dictionary<string, int> features)
        {
            secondFeatureId = features["Second"];

            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IFeatureRankSeeder>().SeedMissingRanks();
        }

        private void PlaceTheSecondFeatureAtSeven()
        {
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database
                .ExecuteSql($"UPDATE Features SET ManualRank = 7 WHERE Id = {secondFeatureId}");
        }

        private void GivenTheDatabaseRefusesTheNewPlaceOfTheFirstFeature()
        {
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.ExecuteSqlRaw(
                "CREATE TRIGGER RefuseAPlace BEFORE UPDATE OF ManualRank ON Features WHEN NEW.Name = 'First' BEGIN SELECT RAISE(ABORT, 'refused'); END;");
        }

        private List<(string Name, int? Place)> ThePlacesNow()
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features
                .AsNoTracking()
                .OrderBy(feature => feature.ManualRank)
                .ThenBy(feature => feature.Id)
                .AsEnumerable()
                .Select(feature => (feature.Name, feature.ManualRank))];
        }

        private static HashSet<string> TypesThatTakeTheRetryStrategy()
            => TypesCalling(method => method.Name == "CreateExecutionStrategy");

        private static HashSet<string> TypesThatOpenATransactionOnTheDatabaseContext()
            => TypesCalling(method => method.Name is "BeginTransaction" or "BeginTransactionAsync" && method.DeclaringType.Name == "DatabaseFacade");

        private static HashSet<string> TypesCalling(Func<MethodReference, bool> isTheCall)
            => [.. AllTypes(ProductionModule.Value.Types)
                .SelectMany(type => type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions)
                    .Where(instruction => instruction.Operand is MethodReference called && isTheCall(called))
                    .Select(_ => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+'))))];

        private static IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> types)
            => types.SelectMany(type => AllTypes(type.NestedTypes).Prepend(type));

        private sealed class ThisInstanceOwnsTheOrder : IFeatureOrderingPolicyProvider
        {
            public FeatureOrderingPolicy GetPolicy() => FeatureOrderingPolicy.ManualOrder;
        }

        private sealed class SomebodyActsWhenTheSeedAsksForTheTrackersSequence(IFeatureOrdering real, Action somebodyActs) : IFeatureOrdering
        {
            public IEnumerable<Feature> Order(IEnumerable<Feature> features) => real.Order(features);

            public IEnumerable<FeatureOrderKey> Order(IEnumerable<FeatureOrderKey> orderKeys) => real.Order(orderKeys);

            public IEnumerable<FeatureOrderKey> OrderBySourceOrder(IEnumerable<FeatureOrderKey> orderKeys)
            {
                var sequence = real.OrderBySourceOrder(orderKeys).ToList();
                somebodyActs();
                return sequence;
            }
        }

        private sealed class RecordingDispatcher : IDomainEventDispatcher
        {
            public List<int> RankChanges { get; } = [];

            public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : IDomainEvent
            {
                if (domainEvent is FeatureRankChanged changed)
                {
                    RankChanges.Add(changed.FeatureId);
                }

                return Task.CompletedTask;
            }
        }
    }
}
